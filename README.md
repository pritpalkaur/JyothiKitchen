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
dotnet user-secrets set "Jwt:Key" "<a-long-random-secret>"
```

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
npm start          # http://localhost:4200
npm test
```

## Roadmap

- [x] Phase 1: Scaffolding and repository
- [x] Phase 2: Domain model and database
- [ ] Phase 3: API foundation (error handling, validation, logging)
- [ ] Phase 4: Authentication (Identity + JWT + refresh tokens)
- [ ] Phase 5: Catalogue API (menu, customisation, deals)
- [ ] Phase 6: Cart and checkout (server-side pricing, GST, delivery rules)
- [ ] Phase 7: Orders and tracking
- [ ] Phase 8: Angular storefront
- [ ] Phase 9: Admin panel
- [ ] Phase 10: Tests, hardening and documentation

## Branding

All branding, text and imagery are original to Jyothi Kitchen.
