using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace SmartGear_Online.Middleware
{
    /// QUESTION 10: SECURITY HEADERS
    /// Adds security headers to all responses
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var headers = context.Response.Headers;

            // Prevent MIME-type sniffing
            headers.Append("X-Content-Type-Options", "nosniff");

            // Prevent clickjacking — site is never embedded in frames
            headers.Append("X-Frame-Options", "DENY");

            // Referrer policy — send origin only on same-origin, nothing on cross-origin
            headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

            // Permissions-Policy — disable powerful browser features we don't use
            headers.Append("Permissions-Policy",
                "camera=(), microphone=(), geolocation=(), payment=(), usb=(), " +
                "magnetometer=(), gyroscope=(), accelerometer=()");

            // Content Security Policy — allows the assets actually referenced
            // in _Layout.cshtml (Bootstrap/jQuery via CDN, Google Fonts) plus
            // self-hosted files under wwwroot/lib and wwwroot/css. Inline
            // scripts/styles are required because Razor views and sections
            // emit inline <script>/<style> blocks; these should be migrated to
            // external files + nonces in a later hardening pass.
            headers.Append("Content-Security-Policy",
                "default-src 'self'; " +
                "script-src 'self' 'unsafe-inline' https://code.jquery.com https://cdn.jsdelivr.net; " +
                "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://fonts.googleapis.com; " +
                "font-src 'self' https://fonts.gstatic.com; " +
                "img-src 'self' data: https:; " +
                "connect-src 'self' ws: wss:; " +
                "object-src 'none'; " +
                "base-uri 'self'; " +
                "form-action 'self'; " +
                "frame-ancestors 'none';");

            await _next(context);
        }
    }
}
