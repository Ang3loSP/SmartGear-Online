# SmartGear-Online — Phase 1 UI Audit Report

**Project:** SmartGear-Online (ASP.NET Core 8 MVC e-commerce)
**Date:** 2026-12-09
**Status:** Complete — read-only audit, no files modified
**Goal:** Document the current UI state as a baseline before any redesign work

---

## 1. Executive Summary

The UI is a dark "liquid-glass" design system (midnight indigo + frosted glass surfaces) built on Bootstrap 5.3.3 + jQuery 3.6.0, delivered as ~30 Razor views (.cshtml) with ~1600 lines of custom CSS across 8 files and ~850 lines of client-side JS across 6 files. The app is production-deployed on Azure App Service with 53 passing tests.

**Key finding:** The SASS source (`wwwroot/scss/`) is incomplete — only 2 of 14 referenced partials exist on disk. `site.css` (1108 lines) is hand-maintained, creating a build pipeline gap.

**Key constraint:** Nothing can break — all controllers, actions, form posts, CSRF tokens, anti-forgery, SignalR hubs (`/chathub`, `/inventoryhub`), and AJAX endpoints must keep working during any redesign.

---

## 2. Layout Shell (shared across all views)

| File | Role |
|---|---|
| `Views/Shared/_Layout.cshtml` | Root layout. Loads Bootstrap 5.3.3 CSS/JS (CDN), jQuery 3.6.0 (CDN), FontAwesome (self-hosted `wwwroot/lib`), Google Fonts (CDN), `site.css`, `site.js` |
| `Views/Shared/_Navigation.cshtml` | Sticky navbar with role-gated Admin dropdown, cart badge (`#cartCountBadge`), login/register |
| `Views/Shared/_Footer.cshtml` | Dark footer with quick links, contact info, social icons (`#` placeholders — not live) |
| `Views/Shared/Error.cshtml` | Generic error page with RequestId display |
| `Views/Shared/_ValidationScriptsPartial.cshtml` | jQuery + jQuery Validate + Unobtrusive (CDN via cdnjs) + `validation.js` |
| `Views/_ViewStart.cshtml` | `Layout = "_Layout"` |
| `Views/_ViewImports.cshtml` | TagHelpers, model namespaces |

**CSP implication:** `_Layout.cshtml` loads external CDNs (Bootstrap CSS/JS, jQuery, Google Fonts) and Razor views emit inline `<script>`/`<style>` blocks — the CSP must allow `unsafe-inline` + CDN script/style sources.

---

## 3. Page Views Inventory (~24 content views)

| Area | Views | Purpose |
|---|---|---|
| Home | `Index.cshtml` | Hero section, featured products (3 hardcoded cards), testimonials, CTA band, contact modal with AJAX POST to `/Home/ContactAjax` |
| Home | `About.cshtml` | Company story, 3 feature cards |
| Home | `Contact.cshtml` | Server-posted contact form with TempData alerts |
| Home | `Privacy.cshtml` | POPIA privacy policy |
| Product | `Index.cshtml` | Catalog with sidebar filter (search, category, price, stock), client-side sort/filter, pagination |
| Product | `Details.cshtml` | Product image, stock status, add-to-cart form |
| Product | `Edit.cshtml` | Admin product edit form |
| Product | `ApiDemo.cshtml` | jQuery AJAX demo against `/api/products` (CRUD) |
| Product | `_ProductCard.cshtml` | Reusable product card partial |
| Cart | `Index.cshtml` | Cart table, quantity controls, discount code, order summary, AJAX totals recalc |
| Customization | `Create.cshtml` | Live color/logo/text preview with client-side price calculation |
| Order | `Checkout.cshtml` | Multi-step form (cart review, shipping, billing, payment), PAN masked client-side |
| Order | `Confirmation.cshtml` | Order success page, email status, track/continue shopping |
| Order | `History.cshtml` | Order history table with status badges |
| Order | `Track.cshtml` | Order tracking timeline (5 steps) with sticky order summary |
| Account | `Login.cshtml` | Login form with ReturnUrl support |
| Account | `Register.cshtml` | Registration with strong password validation |
| Account | `Profile.cshtml` | User profile info and order statistics |
| Account | `AccessDenied.cshtml` | Role-based access denied page |
| Admin | `Dashboard.cshtml` | Sales metrics cards, Chart.js revenue chart, low-stock alerts, top products |
| Admin | `Inventory.cshtml` | Product inventory table with AJAX delete |
| Admin | `AddProduct.cshtml` | Admin add-product form |
| Chat | `Index.cshtml` | SignalR live chat with private messaging, typing indicator, online users |
| Shared | `Error.cshtml` | Generic error page |

---

## 4. CSS Inventory (8 files, ~1600 lines total)

| File | Lines | Purpose |
|---|---|---|
| `wwwroot/css/site.css` | 1108 | Main liquid-glass design system: dark midnight-indigo theme, glass cards, buttons, forms, tables, alerts, modals, hero, responsive breakpoints, focus-visible, reduced-motion |
| `wwwroot/css/chat.css` | 213 | Chat layout, messages pane, typing indicator, private-target bar, composer, active users |
| `wwwroot/css/cart.css` | 79 | Cart item hover, quantity controls, sticky summary overrides, remove animation |
| `wwwroot/css/checkout.css` | 40 | Progress step indicators, sticky summary card (`top: 100px`) |
| `wwwroot/css/track.css` | 86 | Timeline vertical line + markers, pulse animation, print styles |
| `wwwroot/css/product.css` | 33 | Product card hover lift, filter sidebar sticky (`top: 100px`) |
| `wwwroot/css/customization.css` | 35 | Color picker button states, preview overlay transitions |
| `wwwroot/css/admin-dashboard.css` | 29 | Colored border-left cards, card hover shadow |

### Critical CSS/JS coupling (must not break during redesign)

- `cart.css` `.order-summary-card { position: static; }` overrides `site.css` `.card:hover` lift — scoped correctly
- `checkout.css` `.summary-card { position: sticky; top: 100px; }` — navbar also uses Bootstrap's `sticky-top`; this offset is page-specific
- `product.css` `.filter-sidebar { position: sticky; top: 100px; }` — same navbar offset concern
- `customization.css` `.custom-preview { position: sticky; top: 100px; }` — same concern
- `track.css` `.summary-card { position: sticky; top: 100px; }` — duplicate of checkout.css pattern

### Accessibility features already present

- Skip link (`_Layout.cshtml` line 29)
- Focus-visible outlines (`site.css` lines 993-1002)
- `prefers-reduced-motion` media query (`site.css` lines 1035-1047)
- Form labels via `asp-for` + `form-label` tag helpers (most forms)
- Chat messages render via `textContent` (XSS-safe)

### Accessibility gaps (baseline)

- Inconsistent `aria-label` on buttons
- Some status indicators rely on color only
- Contrast on frosted-glass overlays needs verification
- Focus order / logical tab sequence not verified

---

## 5. JavaScript Inventory (6 files, ~850 lines total)

| File | Lines | Purpose | Coupled to view via |
|---|---|---|---|
| `wwwroot/js/site.js` | 253 | Cart count AJAX, debounced search suggestions, toasts, back-to-top, navbar glass-on-scroll | `#cartCountBadge` (_Navigation), `#searchInput` (Product/Index) |
| `wwwroot/js/cart.js` | 272 | Cart totals calc, quantity update/remove AJAX, discount apply | `#totalsConfig` (Cart/Index), calls `updateCartCount()` from site.js |
| `wwwroot/js/checkout.js` | 158 | Card input formatting, shipping/billing toggle, submit guard, PAN masking | `#totalsConfig` (Checkout), inline `onchange="updateShipping()"` / `onchange="toggleBillingAddress()"` |
| `wwwroot/js/track.js` | 49 | Timeline marker animation, print button | `button.btn-outline-primary` (Track.cshtml) |
| `wwwroot/js/admin-dashboard.js` | 117 | Chart.js revenue chart, period filter buttons | `window.__dailyRevenue` (Dashboard.cshtml), inline `onclick="filterByPeriod()"` |
| `wwwroot/js/validation.js` | 47 | jQuery Validate custom methods (strongpassword, southafricanphone, postalcode, lettersonly) | `_ValidationScriptsPartial` |

### Critical inline JS/view couplings (must not break during redesign)

- Product/Index.cshtml: `onclick="sortBy('name')"` etc., `onchange="applyFilters()"`, `onclick="filterByPrice()"`, `onclick="clearFilters()"`
- Checkout.cshtml: `onchange="updateShipping()"`, `onchange="toggleBillingAddress()"`
- Admin/Inventory.cshtml: `onclick="deleteProduct(@product.ProductId)"` with inline antiforgery token
- Admin/Dashboard.cshtml: `onclick="filterByPeriod('month')"` etc., `window.__dailyRevenue` inline JSON
- Customization/Create.cshtml: `onchange="updatePreview()"`, `oninput="updatePreview()"`, `onchange="handleLogoUpload(event)"`
- Home/Index.cshtml: contact modal fetch to `/Home/ContactAjax` with `RequestVerificationToken` header

---

## 6. SASS — Build Pipeline Gap

`wwwroot/scss/main.scss` imports 14 partials, but only **2 exist** on disk:

| Exists? | Partial |
|---|---|
| ✅ | `_variables.scss` |
| ✅ | `components/_buttons.scss` |
| ❌ | `components/_cards.scss` |
| ❌ | `components/_navigation.scss` |
| ❌ | `components/_forms.scss` |
| ❌ | `components/_modals.scss` |
| ❌ | `layouts/header.scss` |
| ❌ | `layouts/footer.scss` |
| ❌ | `layouts/sidebar.scss` |
| ❌ | `pages/home.scss` |
| ❌ | `pages/products.scss` |
| ❌ | `pages/cart.scss` |
| ❌ | `pages/checkout.scss` |
| ❌ | `pages/order-tracking.scss` |
| ❌ | `pages/admin-dashboard.scss` |
| ❌ | `responsive.scss` |

`site.css` (1108 lines, hand-maintained) appears to be the compiled output. Any redesign that touches SASS source will have nowhere to compile to until the missing partials are created or the pipeline is changed.

---

## 7. External Dependencies (CDN)

| Asset | Source | Used by |
|---|---|---|
| Bootstrap 5.3.3 CSS | `cdn.jsdelivr.net` | `_Layout.cshtml` |
| Bootstrap 5.3.3 JS | `cdn.jsdelivr.net` | `_Layout.cshtml` |
| jQuery 3.6.0 | `code.jquery.com` | `_Layout.cshtml`, `_ValidationScriptsPartial` |
| jQuery Validate 1.19.5 | cdnjs | `_ValidationScriptsPartial` |
| jQuery Validate Unobtrusive 3.2.12 | cdnjs | `_ValidationScriptsPartial` |
| Chart.js | `cdn.jsdelivr.net` | Admin/Dashboard.cshtml |
| SignalR browser client | `cdn.jsdelivr.net` | Chat/Index.cshtml |
| Google Fonts (Inter, Space Grotesk, DM Mono) | `fonts.googleapis.com` | `_Layout.cshtml` |
| FontAwesome | self-hosted `wwwroot/lib` | All views |

---

## 8. Production Constraints (from code review)

| Constraint | Evidence |
|---|---|
| CSRF / anti-forgery on all form posts | `@Html.AntiForgeryToken()` in every form; `RequestVerificationToken` header on AJAX |
| Role-based admin gating | `User.IsInRole("Admin")` in nav, inventory, dashboard |
| SignalR hubs | `ChatHub` (`/chathub`), `InventoryHub` (`/inventoryhub`) |
| AJAX endpoints | `/Cart/AddToCart`, `/Cart/UpdateQuantity`, `/Cart/RemoveFromCart`, `/Cart/ApplyDiscount`, `/Cart/GetCartCount`, `/Product/SearchSuggestions`, `/Home/ContactAjax`, `/api/products/*`, `/Admin/DeleteProduct/{id}` |
| 53 tests passing | 31 original + 22 new (Order, Product repo, EmailQueue, edge cases) |
| Build: 0 warnings, 0 errors | `dotnet build --configuration Release /p:TreatWarningsAsErrors=true` |

---

## 9. WCAG / Accessibility Baseline Observations

| Check | Status |
|---|---|
| Skip link present | ✅ `_Layout.cshtml` line 29 |
| Focus-visible outlines | ✅ `site.css` lines 993-1002 |
| `prefers-reduced-motion` | ✅ `site.css` lines 1035-1047 |
| Form labels (`asp-for` + `form-label`) | ✅ Most forms use tag helpers |
| ARIA labels on buttons | ⚠️ Inconsistent — some have `aria-label`, many don't |
| Chat messages use `textContent` (XSS-safe) | ✅ `Chat/Index.cshtml` |
| Color-only status indicators | ⚠️ Badges use color + text, but some status dots are color-only |
| Contrast on frosted-glass overlays | ⚠️ Needs verification (dark text on semi-transparent glass) |
| Focus order / logical tab sequence | ⚠️ Not verified |

---

## 10. Phase 1 Conclusion

The audit is complete. **No files were modified.** The baseline is fully documented. The redesign should proceed view-by-view (or component-by-component) starting with the most impactful pages, preserving all inline `onclick`/`onchange` handlers, AJAX endpoints, CSRF tokens, and SignalR connections until each is explicitly migrated.

**Recommended next step (Phase 2):** Define the redesign look & feel direction, then create a redesign document and implement incrementally with per-view verification.

---

## Appendices

- Full file inventory: 24+ views, 8 CSS files, 6 JS files, 2 layout partials
- Test count: 53 passing (31 original + 22 new during production-readiness work)
- Build status: Clean, 0 warnings, 0 errors with `TreatWarningsAsErrors`
