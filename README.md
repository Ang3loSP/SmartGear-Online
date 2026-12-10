# SmartGear Online 🛒

> A production-grade e-commerce web application built with **ASP.NET Core 8 MVC** & **C#**, developed as part of the Full Stack Web & Software Development programme at the Academic Institute of Excellence (AIE).

## Live Demo 
> Deployed on Azure - https://smartgear-angelopuza-bge0fma2hcfzfwdf.southafricanorth-01.azurewebsites.net/

---

## 📌 Overview

SmartGear Online is a production-style e-commerce platform for customisable sports gear — covering the full development lifecycle from database design & user authentication through to real-time features, reporting & cloud deployment.

The platform supports product browsing, session-based cart management, order processing, product customisation, an admin dashboard, & real-time chat via SignalR.

---

## 🛠 Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8.0 MVC |
| Language | C# |
| Database | SQL Server (LocalDB dev / Azure SQL prod) |
| ORM | Entity Framework Core 8 (code-first migrations) |
| Auth | ASP.NET Core Identity (roles: Admin, Customer) |
| Real-Time | SignalR (chat & inventory hubs) |
| Email | SMTP via MailKit (`NotificationService`; logs locally when unconfigured) |
| Payments | `IPaymentGateway` / `SimulatedPaymentGateway` (DI-registered singleton) |
| Testing | xUnit (`SmartGearOnline.Tests`, 53 passing) |
| Caching | In-memory cache + response caching |
| Cloud | Microsoft Azure (Azure App Service) |
| Container | Docker (multi-stage build) |
| CI/CD | GitHub Actions (build, test with `TreatWarningsAsErrors`, publish) |
| Dev Tools | Visual Studio 2022, SSMS, Git |

---

## ✨ Features

- **Product Catalogue** — browse, search & filter by category with response caching
- **Shopping Cart** — session-based cart with add, update, remove & discount code support
- **Product Customisation** — custom colour, text & logo options per product
- **User Authentication** — register, login, logout & profile via ASP.NET Core Identity
- **Role-Based Access** — Admin & Customer roles with policy-based authorisation
- **Order Processing** — full lifecycle from cart → checkout → confirmation → tracking
- **Admin Dashboard** — sales metrics, low-stock alerts, recent orders & inventory management
- **Real-Time Chat** — SignalR-powered live chat hub (SignalR Live Support Drawer)
- **Security** — CSRF protection, security headers middleware (CSP, X-Frame-Options, Referrer-Policy, Permissions-Policy), rate limiting on login/register, cookie hardening, data protection key persistence
- **Reporting** — sales reports, revenue breakdowns & inventory status
- **Testing** — 53 automated xUnit tests (all passing) covering cart totals, discount-code validation, order status transitions, transactional integrity, product pagination/search/category, repository queries & email queue behaviour
- **Health** — `/health` endpoint (EF Core db check) for load balancer / uptime monitoring
- **Reliability** — `EnableRetryOnFailure` on DbContext, bounded email channel with blocking write (no silent drops), graceful shutdown considerations
- **Currency** — South African Rand (ZAR) across server, views & client-side JS

---

## 🏗 Architecture

- **Pattern:** MVC (Model-View-Controller) with Repository & Service layers
- **Repository Pattern:** `IProductRepository`, `IOrderRepository` — data access abstracted from controllers; DB-level pagination (Skip/Take in SQL), missing indexes added for `Products.IsActive` and `Orders(Status, OrderDate)`
- **Service Layer:** `IOrderService`, `ICartService`, `INotificationService`, `IReportService`, `IPaymentGateway` — business logic isolated from controllers; outbound emails are queued on a bounded channel (`EmailQueue`) and drained off the request path by a background worker (`EmailWorker`); durable `EmailOutbox` model persists outbox state
- **Middleware:** Custom request logging, **security headers** (CSP, clickjacking, referrer policy, permissions policy), **correlation ID** (`X-Request-ID`) middleware for distributed tracing
- **Filters:** Global exception filter & logging action filter
- **Database:** Relational schema with EF Core code-first migrations & seed data; automatic migration on startup (`Database.MigrateAsync()`)
- **Session:** Shopping cart persisted in server-side session as JSON
- **Rate Limiting:** Fixed-window policies (10 req/min on login/register, 120 req/min on API)
- **Data Protection:** Key ring persisted to `App_Data/DataProtection-Keys` on disk (survives redeploy/restart)

---

## 🔐 Default Admin Account

On first run, the application seeds a default admin account using a password
read from .NET user-secrets — **the password is never stored in source control**.

| Field | Value |
|---|---|
| Email | `admin@smartgear.com` |
| Password | *Set via `dotnet user-secrets`, see Setup step 3 below* |

> If `SeedAdmin:Password` is not configured, the app will skip admin seeding
> and print a warning with the exact command to run.

---

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) or SQL Server LocalDB
- [Visual Studio 2022](https://visualstudio.microsoft.com/) (optional)
- [Docker](https://www.docker.com/) (optional, for containerised deployment)

### Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/Ang3loSP/SmartGear-Online.git
   cd SmartGear-Online
   ```

2. **Configure the database connection**

   Update `appsettings.json` with your SQL Server instance:
   ```json
   "ConnectionStrings": {
     "SmartGearConnection": "Server=(localdb)\\mssqllocaldb;Database=SmartGearDb;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=False"
   }
   ```

3. **Set the admin seed password (required)**

   The default admin account password is never stored in source control.
   Set it locally with .NET user-secrets:
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "SeedAdmin:Password" "YourStrongPassword123!"
   ```

4. **Apply migrations**
   ```bash
   dotnet ef database update
   ```
   > Not strictly required for local dev — the app now calls `Database.MigrateAsync()`
   > automatically on startup, applying any pending migrations before seeding
   > roles & the admin account.

5. **Run the application**
   ```bash
   dotnet run
   ```
   Navigate to `https://localhost:{port}` in your browser.

   > Alternatively open `SmartGear Online.sln` in Visual Studio & press **F5**.

6. **(Optional) Enable real email delivery**

   Order confirmations & status-update emails are sent over SMTP (MailKit) once
   the `Email` section is populated — set via user-secrets so credentials never
   reach source control:
   ```bash
   dotnet user-secrets set "Email:Host" "smtp.yourprovider.com"
   dotnet user-secrets set "Email:Port" "587"
   dotnet user-secrets set "Email:UserName" "you@yourprovider.com"
   dotnet user-secrets set "Email:Password" "your-smtp-password"
   ```
   With `Email:Host` empty (the default), notifications are logged instead of
   sent, so the app works locally with no mail server.

7. **(Optional) Build & run with Docker**

   ```bash
   docker build -t smartgear-online .
   docker run -p 8080:8080 smartgear-online
   ```
   Navigate to `http://localhost:8080`. Health check available at `/health`.

   A `docker-compose.yml` is also present at the repo root for multi-service
   local development.

---

## 🧪 Testing

Automated tests live in `SmartGearOnline.Tests` (net8.0, xUnit) and run
EF Core against an in-memory SQLite database — no SQL Server needed.

**53 tests total** (31 original + 22 added during production-readiness work):

Coverage:
- **Order placement** — totals persist, stock is decremented, overselling / inactive
  products / empty carts are rejected, and nothing is persisted on failure
- **Discount codes** — percentage & fixed amounts, free shipping, expiry,
  case-insensitivity, and out-of-range caps
- **Order status transitions** — forward-only state machine, cancellation restores
  stock in the same transaction, delivered is terminal
- **Product repository** — DB-level pagination, inactive exclusion, count, search,
  category filtering, name existence, cache invalidation on add
- **Order repository** — customer orders, recent orders ordered by date,
  order + items + product inclusion, unknown order returns null
- **Email queue** — null safety, channel readability, bounded channel capacity
- **Edge cases** — max order value, max items per order, cancel-then-reconfirm,
  null cart, overlong discount codes

Run the full suite with:
```bash
dotnet test SmartGearOnline.Tests
```
All **53 tests pass** (`Failed: 0`).

Build with warnings-as-errors (CI uses this):
```bash
dotnet build "SmartGear Online.sln" --configuration Release /p:TreatWarningsAsErrors=true
```

---

## ☁ Deployment

The application is configured for deployment to **Microsoft Azure App Service**.
Update the connection string in `appsettings.json` (or via Azure App Service environment variables) before deploying.

**CI/CD:** GitHub Actions workflow at
`.github/workflows/master_smartgear-angelopuza.yml` runs on push to `master`:
restore → build with `TreatWarningsAsErrors=true` → run tests → publish → deploy
to Azure App Service production slot.

**Docker:** Multi-stage Dockerfile at the repo root. Builds with the .NET 8 SDK,
runs on `mcr.microsoft.com/dotnet/aspnet:8.0` as non-root user `appuser` on port
8080, with a `/health` endpoint for orchestration health checks.

---

## 🎨 UI / Design System

SmartGear Online uses a custom **Athletic Performance Design System** — a single
source of truth stylesheet at `wwwroot/css/smartgear-app.css` (3600+ lines) that
replaces the previous fragmented CSS/SCSS pipeline. Key characteristics:

- **CSS custom properties** (`--accent-volt`, `--accent-cobalt`, `--radius-card`, etc.) for theme tokens
- **Glassmorphism** — backdrop-filter blur panels, translucent surfaces, hairline borders
- **Volt accent color** (`#CCFF00`) used for CTAs, active states, and highlights
- **Dark canvas** (`#09090B`) with elevated surfaces (`#121216`) and hover layers
- **Typography:** Inter (body) + Space Grotesk (headings/display)
- **Accessibility:** skip link, `:focus-visible` rings (3px `#9fb6ff`), ARIA labelling, reduced-motion support
- **Responsive:** mobile-first breakpoints, collapsible nav, sticky glass navbar

All product imagery now ships as **SVG** (`wwwroot/images/products/*.svg`) for
scalability and crisp rendering at any size.

---

## 🖼 Image Guidelines

Product imagery ships as SVG in `wwwroot/images/products/`:

| File | Used for | Notes |
|---|---|---|
| `images/products/jersey1.svg` | Featured jersey card | Scalable vector, crisp at any size |
| `images/products/jersey2.svg` | Secondary jersey variant | Same style family as jersey1 |
| `images/products/shoe1.svg` | Featured shoe card | Side-angle sports shoe |
| `images/products/shoe2.svg` | Secondary shoe variant | Same style family as shoe1 |
| `images/products/gear1.svg` | Featured gear card | Training/sports equipment |
| `images/products/hat1.svg` | Accessory / hat card | Headwear variant |
| `images/products/placeholder.svg` | Fallback / missing image | Generic placeholder graphic |

To replace with real photography, export SVGs or optimised JPGs/PNGs at a
consistent aspect ratio (cards crop to `height: 250px; object-fit: cover`).
Compress raster images to under ~200KB each.

---

## 📄 UI Audit (Phase 1)

A comprehensive read-only audit of the existing UI was completed and documented
at `PHASE1_AUDIT.md`. It inventories all ~30 Razor views, CSS/JS assets,
shared partials, external CDN dependencies, and the incomplete SASS pipeline.
The audit serves as the baseline for any future UI redesign.

---

## 🐛 Known Fixes Applied

The following bugs were identified & resolved during development:

| # | Bug | Fix |
|---|---|---|
| 1 | Mixed namespaces (`SmartGearOnline.*` vs `SmartGear_Online.*`) | Standardised all namespaces to `SmartGear_Online.*` |
| 2 | Session key mismatch (`"Cart"` vs `"ShoppingCart"`) | Unified to `"ShoppingCart"` across `CartController` & `OrderController` |
| 3 | `[ApiController]` on MVC `ProductController` | Removed — breaks Razor view rendering |
| 4 | `AdminController.Dashboard()` passed no model to view | Built & passed `AdminDashboardViewModel` with live data |
| 5 | `GetAllOrdersAsync` missing from `IOrderRepository` | Added interface method & implementation |
| 6 | `Register.cshtml` missing `ValidationSummary` | Added — Identity errors were silently swallowed |
| 7 | Phone & password regex too restrictive on registration | Relaxed to accept SA numbers & any special character |
| 8 | Nullable reference warnings across Models & Services | Added `= string.Empty` defaults & nullable `?` navigation properties |
| 9 | Customization items silently lost (empty `ICartRepository`) | `CustomizationController` now saves directly to the session cart |
| 10 | Discount codes validated client-side only | Validation moved server-side via `IOrderService.ApplyDiscountAsync` |
| 11 | Admin seed password hardcoded in source | Read from `dotnet user-secrets` (`SeedAdmin:Password`) |
| 12 | Race condition in `ChatHub` typing indicator | `Dictionary` → `ConcurrentDictionary` |
| 13 | `AddProduct`/`EditProduct` links in Inventory pointed to missing views/actions | Added `AddProduct.cshtml`; `EditProduct` now redirects to the existing `Product/Edit` |
| 14 | Homepage contact modal had no working Send button | Added `HomeController.ContactAjax` JSON endpoint + fetch() wiring |
| 15 | Dead `SearchSuggestions` AJAX call (404 on every keystroke) | Added the missing controller action with debounced client-side calls |
| 16 | Cart badge was tallied client-side | Added AJAX `Cart/GetCartCount` endpoint as the single authoritative source |
| 17 | Response cache wasn't invalidated after product/stock CRUD | Cache versioning busted whenever underlying data changes |
| 18 | Discount codes hardcoded in the service | Moved to configuration (appsettings / user secrets) |
| 19 | Emails fire-and-forgot from the request path | Bounded `EmailQueue` channel + background `EmailWorker` — ordered, no silent loss |
| 20 | Prices presented as USD | Full ZAR (Rand) conversion across server, views & client-side JS |
| 21 | Razor's email heuristic rendered `R@price` as literal text | Rewritten as explicit `@("R" + ...)` expressions |
| 22 | Unused `Inventory` model & dead code | Removed |
| 23 | Mixed-OS look & missing focus affordances | Dark liquid-glass UI restyle + accessibility pass (skip link, `:focus-visible` rings, ARIA labelling, contrast) |
| 24 | `EmailQueue.Enqueue` silently dropped emails when channel was full | Changed `TryWrite` → blocking `WriteAsync().GetAwaiter().GetResult()` so `FullMode.Wait` backpressure is honoured |
| 25 | Security headers missing/deprecated | Removed `X-XSS-Protection`, added `Permissions-Policy`, tightened CSP, added `frame-ancestors 'none'`, `object-src 'none'`, `base-uri 'self'` |
| 26 | No rate limiting on login/register | Added fixed-window rate limiting (10 req/min login, 120 req/min API) |
| 27 | Data protection keys stored in %TEMP% (wiped on redeploy/restart) | Persist keys to `App_Data/DataProtection-Keys` on disk |
| 28 | No health check endpoint | Added `/health` with EF Core db check |
| 29 | No transient fault handling on DbContext | Added `EnableRetryOnFailure(5, 30s)` |
| 30 | Product pagination loaded all products into memory | Rewrote `GetProductsAsync` to paginate at DB level (Skip/Take) with per-page caching |
| 31 | Missing database indexes for hot query paths | Added `IX_Products_IsActive` and `IX_Orders_Status_OrderDate` (migration `AddProductionIndexes`) |
| 32 | No correlation ID for distributed tracing | Added `CorrelationIdMiddleware` (generates/extracts `X-Request-ID`, scopes to logging) |
| 33 | `@:` prefix on `<text>` inside `@if` code block in `Views/Customization/Create.cshtml` | Removed erroneous `@:` that caused `RZ1005` / `CS1501` Razor compile errors |

---

## 👤 Author

**Angelo Puza**
📍 Johannesburg, Gauteng, South Africa
📧 support@smartgear.com
🔗 [GitHub](https://github.com/Ang3loSP) | [Portfolio](https://angelo-puza.co.za)

---

## 📚 Programme Details

**Programme:** Higher Certificate in Full Stack Web & Software Development — NQF Level 5
**Institution:** Academic Institute of Excellence (AIE)
**Lecturer:** Brendon Magwagwa
**Year:** 2025 – 2026

**Competencies demonstrated:**
- C# & .NET 8 backend development
- OOP design principles & SOLID architecture
- Relational database design & EF Core
- MVC architecture with Repository & Service patterns
- ASP.NET Core Identity & role-based security
- Real-time features with SignalR
- Software testing with xUnit
- Cloud deployment on Microsoft Azure & Docker
- CI/CD with GitHub Actions

---

*Project completed as part of ongoing coursework — actively maintained.*
