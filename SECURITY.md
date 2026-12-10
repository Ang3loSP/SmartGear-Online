# Security Policy

## Supported Versions

| Version | Supported          |
|---------|--------------------|
| 1.0.x   | :white_check_mark: |
| < 1.0.0 | :x:                |

## Reporting a Vulnerability

Please do **not** open a public issue for security vulnerabilities. Instead,
contact the maintainer directly:

- Email: support@smartgear.com
- GitHub: https://github.com/Ang3loSP

Include as much detail as you can (affected versions, steps to reproduce,
impact, and any suggested fix). We will acknowledge your report and work with
you on a fix and disclosure timeline.

## Security Design Notes

- **Authentication:** ASP.NET Core Identity with lockout (5 failed attempts /
  15 min), password complexity, unique email, and cookie hardening
  (HttpOnly, Secure=Always, SameSite=Strict).
- **CSRF:** `[ValidateAntiForgeryToken]` on every state-changing POST and AJAX
  endpoint; `RequestVerificationToken` header on AJAX calls.
- **Secrets:** Zero hardcoded secrets. Admin seed password and SMTP credentials
  are read from .NET user-secrets (local) or Azure App Service settings
  (production). `UserSecretsId` is set in the project file.
- **Headers:** `SecurityHeadersMiddleware` applies CSP, `X-Frame-Options: DENY`,
  `Referrer-Policy`, `Permissions-Policy`, `X-Content-Type-Options`,
  `object-src 'none'`, `frame-ancestors 'none'`, and `base-uri 'self'`.
- **Rate limiting:** Fixed-window limits on login/register (10 req/min) and the
  API/cart surface (120 req/min).
- **Payment:** Only the last four digits of a card are ever bound to the server
  model; the full PAN and CVV are never posted, stored, or logged. The default
  payment gateway is a **simulated test-mode** implementation — do not process
  real money through it. Replace with a real provider (Stripe, PayPal, …) via
  the `IPaymentGateway` abstraction before accepting live transactions.
- **Data protection:** Key ring is persisted to `App_Data/DataProtection-Keys`
  so auth cookies survive redeploys/restarts.
- **SQL injection:** EF Core parameterized queries everywhere; check constraints
  on price/quantity fields.
- **File uploads:** Validated by extension **and magic bytes**; sanitized GUID
  filenames; user-supplied names never used on disk.
- **Host header:** `AllowedHosts` is restricted to known hosts (not `"*"`).

## Dependency Scanning

CI runs `dotnet list package --vulnerable` on every push, and Dependabot opens
weekly pull requests for NuGet and npm dependency updates.
