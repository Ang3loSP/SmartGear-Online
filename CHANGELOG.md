# Changelog

All notable changes to SmartGear Online are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/), and this
project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Security
- Restrict `AllowedHosts` to the production Azure host and localhost (was `"*"`)
- Add CORS policy (`AllowedOrigins`) for the `/api/products` endpoint and SignalR hubs
- Add CI package-vulnerability scanning (`dotnet list package --vulnerable`) and Dependabot
- Payment processing moved behind an `IPaymentGateway` abstraction; simulated gateway
  is explicitly marked test-mode only (never process real money through it)
- Add Application Insights telemetry for alerting / observability

### Reliability
- Gate automatic EF Core migration behind `Database:AutoMigrate` (default `true`);
  production can opt out and run migrations as an explicit release step
- Add GitHub Actions dependency-vulnerability scanning step
- Make session Redis-capable (`ConnectionStrings__Redis`) for multi-instance scale;
  falls back to in-memory distributed cache
- Durable email outbox (`EmailOutbox` table + migration): emails are written to the
  outbox before delivery and marked sent afterwards; worker restarts re-enqueue any
  unsent rows (at-least-once delivery)
- Add `docker-compose.yml` for local multi-service development (web + SQL Server)

### Observability
- Add OpenAPI/Swagger docs for the `/api/products` REST API (development only)

### Build / DevOps
- Drop the incomplete SASS compile step from `gulp build` (`site.css` is hand-maintained)
- Add governance files: `LICENSE`, `CHANGELOG.md`, `CONTRIBUTING.md`, `SECURITY.md`, `.env.example`
- Add k6 smoke/load test script (`tests/load/smoke.k6.js`)

### Data / Catalog
- Seed product catalog to match UI redesign mockup: added migration `MatchMockupProductCatalog`
  updating existing product pricing and adding 4 new products (6 total, matching mockup's
  "6 customizable products" catalog claim)
- Product images: replaced all low-quality .jpg placeholders with mockup-style SVG vector art
  (`jersey1.svg`, `shoe1.svg`, `jersey2.svg`, `gear1.svg`, `hat1.svg`, `shoe2.svg`) in the
  SmartGear obsidian/volt/cobalt design system; added migrations
  `FixProductImageExtensions` and `SwitchProducts1to2ToSVG` so all 6 products reference
  images that exist on disk (no broken-image icons or placeholder-quality JPGs)

## [1.0.0] - 2026-12-09

### Added
- ASP.NET Core 8 MVC e-commerce platform (product catalogue, session cart, checkout,
  order processing, admin dashboard, real-time chat/inventory via SignalR)
- ASP.NET Core Identity with Admin/Customer roles, password policy, lockout
- CSRF anti-forgery on all state-changing POSTs; hardened cookies
- Security-headers middleware (CSP, X-Frame-Options DENY, Referrer-Policy,
  Permissions-Policy, frame-ancestors 'none')
- Rate limiting: login/register (10 req/min), API (120 req/min)
- Correlation-ID middleware, global exception + logging filters, `/health` endpoint
- Data-protection keys persisted to `App_Data/DataProtection-Keys`
- Bounded email channel + background `EmailWorker` (no silent drops)
- 53 xUnit tests (order placement/totals/stock, discount codes, status transitions,
  repositories, email queue, edge cases)
- Docker multi-stage build, non-root `appuser`, `/health` healthcheck
- GitHub Actions CI/CD (build with warnings-as-errors, test, publish, deploy to
  Azure App Service Production slot)

### Fixed
- 32 known bugs resolved (namespaces, session key, admin dashboard model, cart
  customization persistence, server-side discount validation, admin seed password
  from user-secrets, ChatHub typing race condition, response-cache invalidation,
  ZAR pricing, security headers, data-protection key persistence, DB indexes,
  pagination at DB level, and more — see README "Known Fixes Applied")
