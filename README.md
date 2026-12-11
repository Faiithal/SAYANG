# SAYANG

**Surplus Allocation for Your Available Near-expiry Goods**

SAYANG is a pickup-only surplus-food marketplace built as a C# ASP.NET Core MVC web application. Partner food establishments publish near-expiry but still consumable food at a discount; buyers browse listings, reserve a quantity, receive a pickup code, and pay in person during the pickup window.

> Course project for **COMP 019 — Applications Development and Emerging Technologies**, Polytechnic University of the Philippines.

---

## Current status

| Area | Status |
|---|---|
| Domain models + EF Core schema | Implemented |
| Food listing CRUD (MVC) | Implemented |
| Food listing unit tests | Implemented |
| Buyer / store accounts and authentication | Planned |
| Browse, food details, reservation and pickup flow | Planned |
| Role-specific layouts (guest / buyer / store) | Planned |
| Deployment | Planned (Sprint 6) |

The current slice is the **FoodListing** vertical: model, EF Core migration, controller, Razor views, and NUnit tests. Authentication is not wired up yet, so `FoodListingController.Create` temporarily assigns `StoreId = 1`.

---

## Tech stack

- **.NET 11** / ASP.NET Core MVC (Razor views)
- **Entity Framework Core 11** with **SQL Server LocalDB** (code-first migrations)
- **Bootstrap 5.3.8** UI kit, vendored in `SAYANG.Web/wwwroot/lib/bootstrap` (no CDN)
- **NUnit 4** + EF Core InMemory for unit tests
- **C# 15**, nullable reference types enabled

---

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/)
- SQL Server LocalDB (installed with Visual Studio 2022, "ASP.NET and web development" workload)
- `dotnet-ef` CLI tool

```powershell
dotnet tool install --global dotnet-ef
```

---

## Getting started

```powershell
# 1. Restore packages
dotnet restore SAYANG.slnx

# 2. Apply migrations to LocalDB
dotnet ef database update --project SAYANG.Web --startup-project SAYANG.Web

# 3. Run the app
dotnet run --project SAYANG.Web
```

The default connection string lives in `SAYANG.Web/appsettings.json`:

```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SAYANGDb;Trusted_Connection=True;MultipleActiveResultSets=true"
```

Then open the HTTPS URL printed in the console (for example `https://localhost:7xxx`). The food listings page is at `/FoodListing`.

### Running tests

```powershell
dotnet test SAYANG.slnx
```

---

## Project structure

```text
SAYANG/
├── SAYANG.slnx
├── README.md
├── docs/
│   ├── PRD.md
│   ├── TECHNICAL-DESIGN.md
│   └── ERD.md
├── SAYANG.Web/
│   ├── Controllers/          # HomeController, FoodListingController
│   ├── Data/                 # ApplicationDbContext + EF configuration
│   ├── Migrations/           # EF Core code-first migrations
│   ├── Models/               # Buyer, Store, FoodListing, Reservation, enums
│   ├── Views/                # Razor views + shared layout
│   ├── wwwroot/              # Bootstrap 5, jQuery, site assets
│   ├── Program.cs            # DI, middleware pipeline, routing
│   └── appsettings.json      # Connection strings and logging
└── SAYANG.Web.Tests/
    └── FoodListingControllerTests.cs
```

---

## Documentation

| Document | Purpose |
|---|---|
| [Product Requirements Document](docs/PRD.md) | What we build, for whom, scope, business rules, UX requirements, definition of done |
| [Technical Design](docs/TECHNICAL-DESIGN.md) | MVC structure, data access, layouts, authentication design, testing, technical debt |
| [ERD & Data Dictionary](docs/ERD.md) | Tables, columns, keys, relationships, enums, migration history |

### Implemented vs. planned routes

| Route | Status |
|---|---|
| `/FoodListing` (Index) | Implemented |
| `/FoodListing/Details/{id}` | Implemented |
| `/FoodListing/Create` | Implemented |
| `/FoodListing/Edit/{id}` | Implemented |
| `/FoodListing/Delete/{id}` | Implemented |
| `/` (Home) | Default MVC page |
| `/Account/*`, `/Food/*`, `/Reservation/*`, `/Store/*` | Planned |

> The buyer-facing routes (`/Food/...`, `/Reservation/...`) are the target architecture. The current `/FoodListing/...` routes are the store-side CRUD slice; `/FoodListing/Details/{id}` will move to `/Food/Details/{id}` when `FoodController` is introduced.

---

## Team

| Member | Role |
|---|---|
| John Michael B. Dumlao | Tech Lead |
| Renz Gabriel A. Evangelista | Developer (Main) |
| Michaela Jocelyn D.G. Marcelo | QA Tester |
| Chelsea H. Capa | Business Analyst |
| Andrea Shane B. Jimena | Documentation / Assistant Developer |

---

## Known gaps (tracked before release)

- Authentication and role-based authorization are not implemented yet; `StoreId` is mocked in `FoodListingController`.
- `Reservation.TotalAmount` is declared as `int` but mapped as `decimal(10,2)` — should be `decimal`.
- Views currently share the default MVC layout; role-specific shells (guest / buyer / store) are planned.
- Reservation creation, pickup-code generation, and store reservation management are not implemented yet.
- No admin console in the MVP; store registration is self-serve.

See the PRD's resolved decisions and the technical design's technical-debt section for details.
