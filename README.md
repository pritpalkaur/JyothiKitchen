# Jyothi Kitchen: Online Food Ordering

A full-stack online food ordering website for **Jyothi Kitchen**, Singapore. Supports **Delivery** and **Self-Pickup**. Prices are in SGD and include 9% GST.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 8), C# |
| Data | Entity Framework Core 8 (Code-First), SQL Server Express |
| Auth | ASP.NET Core Identity + JWT (access + refresh tokens) |
| Cross-cutting | Serilog, FluentValidation, Swagger / OpenAPI, manual DTO mapping |
| Frontend | Angular 21 (LTS), standalone components, signals, Tailwind CSS v4, Angular CDK |
| Tests | xUnit, Moq, Shouldly (backend), Vitest (frontend) |

## Solution structure

```
FoodOrdering/
├── backend/
│   ├── FoodOrdering.Api              Controllers, middleware, Program.cs
│   ├── FoodOrdering.Application      Services, DTOs, interfaces, validators
│   ├── FoodOrdering.Domain           Entities, enums (no dependencies)
│   ├── FoodOrdering.Infrastructure   EF Core DbContext, repositories, migrations, Identity
│   └── FoodOrdering.Tests            xUnit tests
└── frontend/
    └── food-ordering-web             Angular app
```

Dependency rule: `Api → Application ← Infrastructure`, and everything depends on `Domain`. Architecture tests in `FoodOrdering.Tests` enforce it.

## Prerequisites

- .NET SDK 8.0 (pinned in `global.json`)
- Node.js 20.19+ / 22.12+
- SQL Server Express (or any SQL Server instance)

## Getting started

### Backend

```bash
cd backend
dotnet restore
dotnet build
dotnet test
dotnet run --project FoodOrdering.Api --launch-profile https
```

- Swagger UI: https://localhost:7260/swagger
- Health check: https://localhost:7260/health

In Development the API **applies migrations and seeds the starter menu automatically** on startup.

The development connection string is in `FoodOrdering.Api/appsettings.Development.json` (Windows auth, `Server=localhost`). Change it if you use a named instance such as `.\SQLEXPRESS`.

Secrets (such as the JWT signing key) are **never committed**. Use user-secrets:

```bash
cd backend/FoodOrdering.Api
dotnet user-secrets set "Jwt:Key" "<a-long-random-secret, at least 32 bytes>"

# First admin account, created on startup in Development if it doesn't exist
dotnet user-secrets set "AdminSeed:Email" "admin@example.com"
dotnet user-secrets set "AdminSeed:Password" "<at least 10 characters>"
```

The API refuses to start without a valid `Jwt:Key`. In Development, `Seed:SampleOrders` adds a few demo orders so the admin order screens have data before checkout exists.

### Database / migrations

The EF Core CLI is pinned as a local tool:

```bash
dotnet tool restore
cd backend

# add a migration
dotnet ef migrations add <Name> -p FoodOrdering.Infrastructure -s FoodOrdering.Api -o Persistence/Migrations

# apply migrations manually
dotnet ef database update -p FoodOrdering.Infrastructure -s FoodOrdering.Api
```

Seed data (`Infrastructure/Persistence/Seed/MenuSeedData.cs`) includes:

- **Menu:** 9 categories and 47 Indian dishes
- **Customisation:** 8 option groups (spice level, portion size, rice or bread add-ons, and others)
- **Deals:** 4 combo deals
- **Store settings:** delivery fee $5, free delivery from $60, $20 minimum for delivery, open daily 11:00–22:00

The store's contact details are placeholders to update in the admin panel.

### Frontend

```bash
cd frontend/food-ordering-web
npm install
npm start          # http://localhost:4200  (admin: http://localhost:4200/admin)
npm test
```

In development the dev server proxies `/api` and `/uploads` to `https://localhost:7260` (`proxy.conf.json`), so the app and API share one origin, which the HttpOnly refresh cookie needs. Start the API first.

## Checkout

Guest checkout. The browser never sends prices: it sends dish and deal slugs, option-choice ids and deal-slot picks, and the server prices everything from the database.

- `POST /api/v1/orders/quote` returns line prices, delivery fee, total, GST and estimated minutes. Lines that can't be ordered (sold out, missing a required option, invalid deal pick) come back with a `problem`, and order-level blockers (store closed, below the delivery minimum) come back in `issues`. The cart and checkout pages show this quote.
- `POST /api/v1/orders` places the order and returns `201` with the confirmation. It returns `409 price_changed` if the total differs from the `expectedTotal` the customer saw, and `422 order_not_placeable` if the order can't be placed right now.
- `GET /api/v1/orders/{publicId}` returns the customer's confirmation and status page (`/order/{publicId}` in the app). The id is a non-guessable GUID, and the phone number is masked.
- **Payment:** cash on delivery for delivery orders, pay at counter for pickup. Card and PayNow are not supported yet.
- **Rules:** delivery costs S$5, free from S$60, with a S$20 minimum (all from store settings). Orders are as soon as possible only, with up to 30 lines and 20 of each item. Order numbers are random (`JK-XXXXXX`). Placing orders is rate-limited per IP (`RateLimiting:CheckoutPermitLimit`).
- **Opening hours:** orders are refused outside opening hours. In Development, `Ordering:AllowOrdersWhenClosed` is `true` so you can test at any time.

## Admin

Admins sign in at `/admin` with email and password (`POST /api/v1/auth/login`).

- **Tokens:** a 15-minute JWT access token, kept in memory, and a 7-day refresh token in an `HttpOnly; Secure; SameSite=Strict` cookie scoped to `/api/v1/auth`. Refresh tokens rotate on every use. Reusing an old one revokes every session for that user.
- **Protection:** 5 failed sign-ins lock the account for 5 minutes, and sign-in and refresh are rate-limited per IP.
- **Dishes:** add, edit, mark sold out, and upload or remove a picture (`/api/v1/admin/menu-items`). Pictures are JPEG, PNG or WebP up to 2 MB, checked by their contents, and saved under random names in `wwwroot/uploads` (git-ignored).
- **Orders:** a list with status, type, search and Singapore-date filters and paging, plus order detail (`/api/v1/admin/orders`).

All `/api/v1/admin/*` routes require the `Admin` role (401 without a token, 403 without the role). In Swagger, click **Authorize** and paste the `accessToken` from login.

## API conventions

- **Routes:** every route starts with `/api/v1/`, for example `GET /api/v1/store`. JSON uses camelCase, and enums are strings such as `"Delivery"`.
- **Errors:** every error is [RFC 7807](https://www.rfc-editor.org/rfc/rfc7807) `application/problem+json`. Each one has a stable `code` and a `correlationId`.

| Status | When | `code` example |
|---|---|---|
| 400 | Validation failed (`errors` holds field messages, keyed in camelCase) | `validation_failed` |
| 401 | Missing, invalid or expired token; wrong password | `unauthorized`, `invalid_credentials` |
| 403 | Signed in without the required role | `forbidden` |
| 404 | Resource not found | `store_not_configured` |
| 409 | Concurrent edit or conflict; prices changed at checkout | `concurrency_conflict`, `price_changed` |
| 422 | Business rule violated; order can't be placed now | `business_rule`, `order_not_placeable` |
| 500 | Unexpected error (details are logged, never returned) | `server_error` |

- **Correlation IDs:** send `X-Correlation-ID` to trace a request. If you don't, one is generated. Either way it comes back in the response header and appears on every log line.
- **Phone numbers:** inputs like `9123 4567` or `+65 9123-4567` are accepted and stored as `+6591234567`.

## Roadmap

- [x] Phase 1: Scaffolding and repository
- [x] Phase 2: Domain model and database
- [x] Phase 3: API foundation (error handling, validation, logging)
- [x] Phase 4: Authentication (Identity + JWT + refresh tokens)
- [x] Phase 5b: Catalogue admin endpoints (create/edit dishes, prices, availability, pictures)
- [x] Phase 5a: Catalogue API, public read (categories, menu filters, dish options, deals)
- [x] Phase 6: Cart and checkout (server-side pricing, GST, delivery rules; cash on delivery / pay at counter)
- [ ] Phase 7: Orders and tracking
- [x] Phase 8: Angular storefront (menu, deals, cart, checkout, order confirmation)
- [ ] Phase 9: Admin panel (dishes and order viewing done; order status updates, categories, deals and settings to do)
- [ ] Phase 10: Tests, hardening and documentation

## Branding

All branding, text and imagery are original to Jyothi Kitchen.
