using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace SmartGear_Online.Middleware
{
    /// <summary>
    /// Correlation ID middleware — generates or accepts an X-Request-ID header,
    /// places it in the logging scope so every log entry for the request carries
    /// the same ID, and echoes it back in the response header so clients can
    /// correlate client-side and server-side logs.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        private const string HeaderName = "X-Request-ID";

        private readonly RequestDelegate _next;
        private readonly ILogger<CorrelationIdMiddleware> _logger;

        public CorrelationIdMiddleware(RequestDelegate next,
                                       ILogger<CorrelationIdMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Use the client-supplied ID if present and valid, otherwise generate one.
            var correlationId = context.Request.Headers.ContainsKey(HeaderName)
                ? context.Request.Headers[HeaderName].ToString()
                : Guid.NewGuid().ToString("N");

            if (string.IsNullOrWhiteSpace(correlationId) || correlationId.Length > 128)
                correlationId = Guid.NewGuid().ToString("N");

            // Put the correlation ID in the logging scope so every log entry
            // emitted during this request includes it.
            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["RequestId"] = correlationId
            }))
            {
                // Echo back to the client.
                context.Response.OnStarting(() =>
                {
                    if (!context.Response.Headers.ContainsKey(HeaderName))
                        context.Response.Headers.Append(HeaderName, correlationId);
                    return Task.CompletedTask;
                });

                await _next(context);
            }
        }
    }

    public static class CorrelationIdExtensions
    {
        public static IApplicationBuilder UseCorrelationId(
            this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<CorrelationIdMiddleware>();
        }
    }
}
