using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartGear_Online.Data;
using SmartGear_Online.Models;
using System.Threading;
using System.Threading.Tasks;

namespace SmartGear_Online.Services
{
    /// <summary>
    /// Background service that drains the email queue. It replaces the
    /// fire-and-forget Task.Run pattern in controllers: emails are now
    /// processed sequentially off the request path, and the NotificationService
    /// (scoped) is resolved per-item through its own scope.
    ///
    /// Every outbound email is first written to the durable EmailOutbox table
    /// before delivery and marked IsSent afterwards, so a worker/process crash
    /// can never lose a queued confirmation. On startup any unsent rows are
    /// re-enqueued for delivery (at-least-once semantics).
    /// </summary>
    public class EmailWorker : BackgroundService
    {
        private readonly IEmailQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EmailWorker> _logger;

        public EmailWorker(
            IEmailQueue queue,
            IServiceScopeFactory scopeFactory,
            ILogger<EmailWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Recover emails persisted to the durable outbox but never marked
            // sent (e.g. the worker crashed mid-delivery on a previous run).
            await RecoverUnsentAsync(stoppingToken);

            while (await _queue.Reader.WaitToReadAsync(stoppingToken))
            {
                while (_queue.Reader.TryRead(out var item))
                {
                    await ProcessItemAsync(item, stoppingToken);
                }
            }
        }

        private async Task RecoverUnsentAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var unsent = await context.EmailOutbox
                .Where(e => !e.IsSent)
                .ToListAsync(stoppingToken);

            foreach (var row in unsent)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                _queue.Enqueue(new EmailWorkItem
                {
                    Type = ParseType(row.Type),
                    OrderId = row.OrderId,
                    Email = row.Email,
                    Status = row.Status,
                    OutboxId = row.Id
                });

                _logger.LogInformation(
                    "Recovered unsent outbox email {RowId} (type {Type}, order {OrderId})",
                    row.Id, row.Type, row.OrderId);
            }
        }

        private async Task ProcessItemAsync(EmailWorkItem item, CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

                // Ensure a durable outbox row exists before attempting delivery,
                // so a crash can never lose the email.
                var outbox = item.OutboxId.HasValue
                    ? await context.EmailOutbox.FindAsync(new object?[] { item.OutboxId.Value }, stoppingToken)
                    : null;

                if (outbox == null)
                {
                    outbox = new EmailOutbox
                    {
                        Type = item.Type.ToString(),
                        OrderId = item.OrderId,
                        Email = item.Email,
                        Status = item.Status,
                        CreatedAt = DateTime.UtcNow,
                        IsSent = false
                    };
                    context.EmailOutbox.Add(outbox);
                    await context.SaveChangesAsync(stoppingToken);
                }

                switch (item.Type)
                {
                    case EmailType.OrderConfirmation:
                        await notifications.SendOrderConfirmationEmailAsync(item.OrderId, item.Email);
                        break;
                    case EmailType.OrderStatusUpdate:
                        if (item.Status.HasValue)
                            await notifications.SendOrderStatusUpdateAsync(item.OrderId, item.Status.Value, item.Email);
                        break;
                }

                outbox.IsSent = true;
                outbox.ProcessedAt = DateTime.UtcNow;
                await context.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Shutting down; stop processing.
            }
            catch (Exception ex)
            {
                // Record the failure durably so it is retried on the next
                // worker restart (recovery above re-enqueues unsent rows).
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var outbox = item.OutboxId.HasValue
                        ? await context.EmailOutbox.FindAsync(new object?[] { item.OutboxId.Value })
                        : null;
                    if (outbox != null)
                    {
                        outbox.Attempts++;
                        outbox.ErrorMessage = ex.Message;
                        await context.SaveChangesAsync();
                    }
                }
                catch
                {
                    // Suppress so a failure-recording failure does not mask
                    // the original error or stop the queue from draining.
                }

                // One failing email must not kill the worker or stop the rest
                // of the queue from draining.
                _logger.LogError(ex, "Email worker failed to process item (type {Type}, order {OrderId})",
                    item.Type, item.OrderId);
            }
        }

        private static EmailType ParseType(string type) =>
            type switch
            {
                "OrderStatusUpdate" => EmailType.OrderStatusUpdate,
                _ => EmailType.OrderConfirmation
            };
    }
}
