using System;

namespace SmartGear_Online.Models
{
    /// <summary>
    /// Durable outbox record for outbound email. Survives worker/process
    /// restarts so order confirmations and status-update emails are not lost.
    ///
    /// The EmailWorker writes a row before sending and marks it IsSent after
    /// delivery. On startup any unsent rows (IsSent = false) are re-enqueued,
    /// so a crash never silently drops a queued confirmation.
    /// </summary>
    public class EmailOutbox
    {
        public int Id { get; set; }

        /// <summary>"OrderConfirmation" or "OrderStatusUpdate"</summary>
        public string Type { get; set; } = string.Empty;

        public int OrderId { get; set; }
        public string Email { get; set; } = string.Empty;

        /// <summary>Only set for status-update emails.</summary>
        public OrderStatus? Status { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ProcessedAt { get; set; }
        public int Attempts { get; set; }
        public string? ErrorMessage { get; set; }
        public bool IsSent { get; set; }
    }
}
