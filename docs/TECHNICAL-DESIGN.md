# SAYANG — Technical Design

| | |
|---|---|
| **Project** | SAYANG: Surplus Allocation for Your Available Near-expiry Goods |
| **Architecture** | ASP.NET Core MVC (Razor views) |
| **Stack** | .NET 11, EF Core 11, SQL Server LocalDB, Bootstrap 5, NUnit |
| **Version** | 1.0 |
| **Last updated** | 11 December 2026 |
| **Related** | [PRD](PRD.md) · [ERD](ERD.md) |

---

## 1. Purpose

This document describes **how** SAYANG is structured in code: the MVC layers, data access, view composition, authentication design, testing, and known technical debt. It is the bridge between the PRD (what) and the implementation (code), and it backs Sections III–V of the final project documentation.

---

## 2. Architecture overview

SAYANG follows the standard ASP.NET Core MVC request flow:

```mermaid
flowchart LR
    B[Browser] --> R[Routing]
    R --> C[Controller]
    C --> D[ApplicationDbContext]
    D --> S[(SQL Server)]
    C --> V[ Razor View ]
    V --> L[Layout + Partials]
    L --> B
```

| Layer | Responsibility | Location |
|---|---|---|
| **Model** | Data shape, validation annotations, domain enums | `SAYANG.Web/Models` |
| **View** | Presentation with Razor + Bootstrap 5 | `SAYANG.Web/Views` |
| **Controller** | Request handling, orchestration, ModelState validation | `SAYANG.Web/Controllers` |
| **Data** | EF Core `DbContext`, relationships, indexes | `SAYANG.Web/Data` |
| **Migrations** | Code-first schema history | `SAYANG.Web/Migrations` |
| **Tests** | Controller unit tests with EF InMemory | `SAYANG.Web.Tests` |

Separation of concerns: controllers never emit HTML; views never query the database; the `DbContext` is injected, not constructed by controllers (Dependency Inversion).

---

## 3. Solution structure

```text
SAYANG/
├── SAYANG.slnx
├── README.md
├── docs/
│   ├── PRD.md
│   ├── TECHNICAL-DESIGN.md
│   └── ERD.md
├── SAYANG.Web/
│   ├── Controllers/
│   │   ├── HomeController.cs
│   │   └── FoodListingController.cs
│   ├── Data/
│   │   └── ApplicationDbContext.cs
│   ├── Migrations/
│   ├── Models/
│   │   ├── Buyer.cs
│   │   ├── Store.cs
│   │   ├── FoodListing.cs
│   │   ├── Reservation.cs
│   │   ├── Enums.cs
│   │   └── DateTimeHelper.cs
│   ├── Views/
│   │   ├── FoodListing/   (Index, Details, Create, Edit, Delete)
│   │   ├── Home/
│   │   └── Shared/        (_Layout, Error, _ValidationScriptsPartial)
│   ├── wwwroot/           (Bootstrap 5, jQuery, css, js)
│   ├── Program.cs
│   └── appsettings.json
└── SAYANG.Web.Tests/
    └── FoodListingControllerTests.cs
```

---

## 4. Request lifecycle example — `GET /FoodListing`

1. Routing matches `FoodListingController.Index`.
2. The controller receives `ApplicationDbContext` through constructor injection.
3. `_db.FoodListings.ToList()` runs a LINQ query translated to SQL.
4. The controller returns `View(objFoodListings)`.
5. `_ViewStart.cshtml` applies `_Layout.cshtml`.
6. Razor renders the listing rows with Bootstrap table/card classes.
7. The browser receives HTML; no client-side framework is required (Bootstrap JS bundle only for interactive components).

---

## 5. Data access

### Registration

```csharp
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
```

### DbContext configuration

`ApplicationDbContext.OnModelCreating` currently defines:

- Unique indexes on `Buyers.Email` and `Stores.Email`.
- Enum-to-string conversions for `ListingStatus` and `ReservationStatus` (max length 20).
- `Stores → FoodListings` with cascade delete.
- `FoodListings → Reservations` with cascade delete. `DeletePOST` refuses to delete a listing while any reservation is still `Pending`; once reservations are resolved, the listing and its reservation rows are removed together.
- `Buyers → Reservations` with restrict delete.

### Migrations

| Migration | Change |
|---|---|
| `InitialCreate` | Creates all four tables, keys, FKs, indexes |
| `ChangePickUpByFrom` | Alters `FoodListings.PickUpFrom/PickUpBy` to `time` |
| `ChangeQuantityReserved` | Renames `QuantityAvailable` → `QuantityReserved` |
| `AddCascadeDeleteToListingReservations` | Alters the `Reservations → FoodListings` FK from `Restrict` to `Cascade` to match the model |

Apply with:

```powershell
dotnet ef database update --project SAYANG.Web --startup-project SAYANG.Web
```

---

## 6. Domain model

See [ERD.md](ERD.md) for the full data dictionary. In brief:

- `Buyer` and `Store` are **separate entities/tables** (no shared Identity user). A login is validated against the selected table.
- `FoodListing` belongs to a `Store` and holds the daily pickup window as `TimeOnly`.
- `Reservation` belongs to a `FoodListing` and a `Buyer`, snapshots a concrete pickup `DateTime`, and carries the pickup code and recipient details.
- `ListingStatus = { Available, Expired, SoldOut }`.
- `ReservationStatus = { Cancelled, Pending, PickedUp }`.

---

## 7. Controllers & routing

Default route: `{controller=Home}/{action=Index}/{id?}`.

### Implemented

| Route | Action | Notes |
|---|---|---|
| `/FoodListing` | `Index` | Lists all listings |
| `/FoodListing/Details/{id}` | `Details` | 404 when missing |
| `/FoodListing/Create` | `Create` (GET/POST) | POST validates and saves; `StoreId` is mocked to `1` |
| `/FoodListing/Edit/{id}` | `Edit` (GET/POST) | Updates listing; recomputes `Available/SoldOut` status |
| `/FoodListing/Delete/{id}` | `Delete` (GET/POST) | Confirmation then delete |
| `/` | `Home/Index` | Default MVC page |

### Planned

| Area | Controller | Key actions |
|---|---|---|
| Accounts | `AccountController` | `ChooseRole`, `RegisterBuyer`, `RegisterStore`, `Login`, `Logout` |
| Discovery | `FoodController` | `Browse`, `Details` |
| Reservation | `ReservationController` | `Checkout`, `Confirmation`, `MyReservations` |
| Buyer | `BuyerController` | `Dashboard` |
| Store | `StoreController` | `Dashboard`, `Listings`, `ListingForm`, `Reservations` |

---

## 8. Views & UI composition

### Current state

A single `Views/Shared/_Layout.cshtml` is used by all pages. Bootstrap 5 is vendored in `wwwroot/lib/bootstrap` and referenced locally (no CDN).

### Target: three role shells

Role-specific chrome is a **layout + partial** problem, not a controller problem.

```text
Views/
  _ViewStart.cshtml                 → Layout = "_Layout"          (guest)
  Shared/
    _Layout.cshtml                  (guest shell)
    _LayoutBuyer.cshtml             (buyer shell)
    _LayoutStore.cshtml             (store shell)
    _NavbarGuest.cshtml
    _NavbarBuyer.cshtml
    _NavbarStore.cshtml
    _Footer.cshtml                  (shared; variant by model)
  Food/_ViewStart.cshtml            → "_LayoutBuyer"
  Reservation/_ViewStart.cshtml     → "_LayoutBuyer"
  Store/_ViewStart.cshtml           → "_LayoutStore"
```

`_ViewStart.cshtml` resolves hierarchically per folder, so each view inherits the correct shell without repeating `Layout = ...`.

Each layout is a Bootstrap 5 shell with a sticky footer:

```cshtml
<body class="d-flex flex-column min-vh-100">
    <partial name="_NavbarBuyer" />
    <main class="flex-grow-1">@RenderBody()</main>
    <partial name="_Footer" model="@("buyer")" />
    <script src="~/lib/bootstrap/dist/js/bootstrap.bundle.min.js"></script>
    @await RenderSectionAsync("Scripts", required: false)
</body>
```

- **Navbar**: `navbar navbar-expand-lg`, `navbar-toggler` + collapse target, `navbar-nav me-auto` for links, account name as `navbar-text`, and a **POST** logout form.
- **Footer**: Bootstrap grid (`row g-4`, `col-12 col-lg-4`) with link groups; the "Pickup & food safety" link appears only for authenticated roles.
- **Active link**: `ViewData["Active"]` set per view, or a small `NavLinkTagHelper` comparing `ViewContext.RouteData`.
- **Accessibility**: semantic headings, labelled inputs, visible focus, and a keyboard-operable quantity stepper.

### Why not one layout with role `if`s

A single layout accumulates conditional markup and mixes authorization with presentation. Separate shells keep views declarative and make the role boundary obvious. Footer/nav markup is shared through partials, so DRY is preserved.

---

## 9. Authentication & authorization design

> **Current gap:** `Program.cs` has no authentication middleware, no login, and no `[Authorize]` attributes.

### Planned approach — cookie authentication with claims

Because Buyer and Store are separate tables, a small account service validates credentials against the selected table and issues a cookie.

```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/Login";
    });
builder.Services.AddAuthorization();

// after UseRouting()
app.UseAuthentication();
app.UseAuthorization();
```

On successful login:

```csharp
var claims = new List<Claim>
{
    new(ClaimTypes.NameIdentifier, buyer.BuyerId.ToString()),
    new(ClaimTypes.Name, buyer.Name),
    new(ClaimTypes.Role, "Buyer")   // or "Store"
};
await HttpContext.SignInAsync(
    CookieAuthenticationDefaults.AuthenticationScheme,
    new ClaimsPrincipal(new ClaimsIdentity(claims, "SayangCookie")));
```

Guards:

```csharp
[Authorize(Roles = "Buyer")]  // Food, Reservation, Buyer
[Authorize(Roles = "Store")]  // Store
```

### Passwords

Use `PasswordHasher<T>` from `Microsoft.AspNetCore.Identity` (available without adopting full Identity) or PBKDF2/bcrypt. Never store plaintext. Wrap hashing in an `IAuthService` injected into `AccountController` to demonstrate Dependency Inversion.

### Tenant isolation

Every store query must filter by the `StoreId` claim, and every buyer query by the `BuyerId` claim. Never trust route IDs for ownership checks.

---

## 10. Validation strategy

| Layer | Mechanism |
|---|---|
| Client | HTML5 + jQuery unobtrusive validation (`_ValidationScriptsPartial`) |
| Server | Data annotations + `ModelState.IsValid` in controllers |
| Business rules | Explicit checks before `SaveChanges` |

Implemented in `FoodListingController`:

- `DiscountedPrice < OriginalPrice` (equal prices are rejected).
- `PickUpBy > PickUpFrom`.
- `ExpiryAt` in the future.
- `QuantityTotal >= QuantityReserved` (on edit).
- Status recomputed as `Available` or `SoldOut` on edit.

> The current controller rejects only `DiscountedPrice > OriginalPrice`, so equal prices still pass. `Description` is also intended to be required, but the model has no `[Required]` annotation. Both are tracked as follow-up issues.

Planned additions: reject reservation quantity above available stock, validate pickup date/window against the listing, and enforce unique pickup codes.

---

## 11. Reservation concurrency design

Overselling is the main consistency risk. The reservation action must:

1. Begin a transaction.
2. Re-read the listing row.
3. Compute `available = QuantityTotal − QuantityReserved`.
4. Reject if `requested > available`.
5. Increment `QuantityReserved`; set `SoldOut` when available reaches 0.
6. Insert the reservation with a unique pickup code.
7. Commit.

Use an EF Core transaction and re-check inside it. For higher concurrency, add a row version / optimistic concurrency token to `FoodListing`.

---

## 12. Configuration & secrets

- Development connection string: `SAYANG.Web/appsettings.json` → `ConnectionStrings:DefaultConnection` (LocalDB).
- Do not commit production secrets. Use environment variables or `dotnet user-secrets` for deployed environments.
- Logging levels are configured under `Logging` in `appsettings.json`.

---

## 13. Testing strategy

| Level | Tool | Scope |
|---|---|---|
| Unit | NUnit 4 + EF Core InMemory | Controller actions, validation, status transitions |
| Manual / acceptance | Test cases in the PRD §12 | End-to-end flows and UI states |
| Regression | `dotnet test` | Must pass before merge |

`FoodListingControllerTests` currently covers Index, Create (valid/invalid), Edit, and Delete paths, using a fresh in-memory database per test (`Guid.NewGuid()`), a seeded `Store`, and `TearDown` disposal.

Planned tests: reservation oversell guard, cancellation restores stock, expired listings hidden, cross-store access blocked, pickup-code uniqueness, password hashing.

---

## 14. Deployment & operations

- **Development:** `dotnet run --project SAYANG.Web` (Kestrel) or Visual Studio IIS Express.
- **Database:** LocalDB; migrations applied with `dotnet ef database update`.
- **Target (Sprint 6):** publish to a hosted environment, apply migrations, seed demo data, and smoke-test the buyer and store journeys.
- **Health checks:** verify `/` and `/FoodListing` render after deployment; confirm the connection string points at the deployed database.

---

## 15. Technical debt & known gaps

| Item | Impact | Planned fix |
|---|---|---|
| `StoreId` mocked to `1` in `Create` | Listings not tied to a real store | Resolve from the authenticated store claim |
| No authentication/authorization | Any visitor can access CRUD | Cookie auth + role attributes |
| Plaintext passwords | Security failure | `PasswordHasher` / PBKDF2 |
| `Reservation.TotalAmount` is `int` | Wrong monetary totals | Change to `decimal`, new migration |
| Single shared layout | No role-specific chrome | Three shells + partials |
| No reservation flow | Core value not yet demonstrable | `ReservationController` + transaction |
| No expiry job | Expired listings may still appear | Query filter or scheduled status update |
| No category filters | Browse design incomplete | Deferred to next review |
| No images | Cards use placeholders | Deferred |

---

## 16. Decision log

| Decision | Rationale |
|---|---|
| Separate `Buyer` and `Store` tables | Simpler than full Identity for a course project; role is explicit at login. |
| `TimeOnly` for listing pickup windows | The window repeats daily until expiry. |
| `DateTime` for reservation pickup | Each reservation needs a concrete date + time. |
| `QuantityReserved` counts claimed units | Matches the store copy "Available stock excludes reserved meals"; available is derived. |
| Bootstrap 5 vendored locally | Offline-safe demos and parity with the Figma Bootstrap 5 kit. |
| NUnit + EF InMemory | Fast controller tests without a SQL dependency. |

---

## 17. Conventions

- **Branching:** short-lived feature branches (`feat/…`, `fix/…`, `docs/…`, `test/…`) merged into `main` via pull request.
- **Commits:** Conventional Commits, e.g. `docs: add PRD, technical design and ERD`, `feat(reservation): add atomic stock check`.
- **Code:** nullable reference types on, data annotations on models, DI for the `DbContext`, no business logic in views.
