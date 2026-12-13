# SAYANG — MVP Product Requirements Document

| | |
|---|---|
| **Product** | SAYANG: Surplus Allocation for Your Available Near-expiry Goods |
| **Type** | C# ASP.NET Core MVC web app — EF Core 11 + SQL Server — Bootstrap 5 UI kit (vendored in `wwwroot/lib/bootstrap`) |
| **Version** | v0.3 — Ready for submission |
| **Date** | 11 December 2026 |
| **Owner** | Chelsea H. Capa (Business Analyst) |
| **Team** | J.M.B. Dumlao (Tech Lead), R.G.A. Evangelista (Developer), M.J.D.G. Marcelo (QA), A.S.B. Jimena (Documentation / Asst. Dev) |
| **Sources** | `Final Project Documentation_G4.docx.pdf`; Figma `FGL01qE1phT9len2DLD9ra` → page **Website**; repository `SAYANG.Web` |

**Document scope.** This PRD defines *what* is built, for *whom*, and *how we know it is done*. Screen designs live in Figma; implementation structure lives in the [Technical Design](TECHNICAL-DESIGN.md). It does not prescribe Razor markup or Bootstrap classes.

---

## 1. Summary

SAYANG is a **pickup-only surplus-food marketplace**. Partner food establishments post near-expiry but still consumable food at a discount; buyers browse listings, reserve a quantity, receive a **pickup code**, and pay **in person at the store** during the listed pickup window. The MVP delivers one complete loop:

> **store signs up → posts a listing → buyer signs up → reserves a quantity → store marks it picked up**

As a course project, success is measured by demonstrable, working behaviour rather than market KPIs.

---

## 2. Problem & Goals

**Problem.** Food businesses discard sellable surplus near closing time because there is no low-friction channel to reach nearby price-sensitive buyers before the food expires.

**MVP goals**
1. A store can publish and manage a surplus listing (price, total quantity, expiry, daily pickup window).
2. A buyer can find a listing, reserve a quantity, and collect it with a verifiable pickup code.
3. Reserved stock can never exceed posted stock — **no overselling**.
4. The full lifecycle is demonstrable: `Pending → Picked up` or `Cancelled`.

**Non-goals (deferred).** Delivery, online payment, cart/multi-item checkout, notifications, admin console, images/uploads, password-reset email, buyer-initiated cancellation, category filtering.

---

## 3. Users & Roles

| Role | Description | Access |
|---|---|---|
| **Guest** | Unauthenticated visitor | Home, Our mission, Help centre; listing cards show "Register to view" |
| **Buyer** | Budget-conscious consumer (student, commuter, household) | Browse, food details, reserve, my reservations, buyer dashboard |
| **Store** | Restaurant, bakery, café, grocery (one login per branch) | Store dashboard, listing CRUD, reservation management |
| **Admin** | Platform operator | **Out of scope** — store registration is self-serve |

---

## 4. Scope

| Epic | Capability | Priority |
|---|---|---|
| Accounts | Role selection, buyer sign-up, store sign-up, role-specific login, logout | P0 |
| Discovery | Home, browse + text search, food details | P0 |
| Reservation | Create reservation, pickup code, confirmation, my reservations + status filters | P0 |
| Store | Dashboard metrics, listing create/edit/delete, reservation actions | P0 |
| Platform | Role-based authorization, validation, expiry handling, seeded demo data | P0/P1 |
| Content | Our mission, Help centre | P1 |

**Out of scope:** delivery, cart, online payments, notifications, admin console, images/uploads, password reset, buyer cancellation, category filters.

---

## 5. End-to-End Flows

### Buyer
1. Guest lands on Home → featured listings are locked ("Register to view").
2. Chooses a role → buyer sign-up → logs in.
3. Browses food (text search by food or store name; listings grouped by store).
4. Opens food details → selects quantity → "Reserve _n_ meals".
5. Checkout: recipient name/mobile/email, pickup date + window, pay-at-pickup notice → confirms.
6. Confirmation shows the pickup code (`SYG-MMDD-NNN`), total due, and pickup instructions.
7. Tracks status under **My reservations** (All / Pending / Cancelled / Picked up).

### Store
1. Signs up with store name, pickup address, email, and password.
2. Dashboard shows active listings, meals still available, and reservations today.
3. Adds a listing: name, description, original price, surplus price, total quantity, expiry date + time, pickup from/until (daily).
4. Monitors reservations; matches pickup code + recipient, collects payment, marks **Picked up** — or cancels.
5. Listing leaves the marketplace at expiry or when fully reserved.

---

## 6. Functional Requirements

### Epic A — Accounts

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-A1 | Guest selects a role before sign-up ("User (Buyer)" / "Store"). | Two distinct forms; role is fixed at registration. |
| FR-A2 | Buyer sign-up: Name, Email, Password, Confirm password. | All required; valid and unique email; password ≥ 8 chars and matched; can log in afterwards. |
| FR-A3 | Store sign-up: Store name, Store address, Email, Password, Confirm password. | Address is the pickup location; email unique among stores; success → store dashboard. |
| FR-A4 | Login as Buyer or Store from one screen. | Credentials checked against the selected role; invalid credentials show a clear "Invalid credentials" message. |
| FR-A5 | Logout ends the session. | Protected pages redirect to login. Logout is a POST action. |

### Epic B — Discovery

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-B1 | Home shows hero, up to 4 featured listings, a 3-step explanation, and the footer. | Guests see "Register to view"; CTA routes to role selection. |
| FR-B2 | Browse lists only `Available` listings, grouped by store. | Text search by food or store name; counts (`n stores · n listings · address`); empty state shown. No category chips in MVP. |
| FR-B3 | Food details show description (including what's included and allergens), discounted + original price, discount %, available quantity, expiry, daily pickup window, store address, and pay-at-pickup note. | Quantity bounded by available; total updates live; reserve disabled at 0. |
| FR-B4 | Our mission and Help centre render static content. | Reachable from nav/footer; responsive. |

### Epic C — Reservation

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-C1 | Buyer creates one reservation for **one listing** with recipient name, mobile, email, pickup date, and quantity. | All fields required; quantity ≥ 1 and ≤ available; server re-checks stock inside a transaction. |
| FR-C2 | System generates a unique pickup code in `SYG-MMDD-NNN` format (12 chars). | Code unique; displayed on confirmation and My reservations. |
| FR-C3 | Confirmation page shows code, listing summary, recipient + pickup details, total due, and pickup checklist. | Persisted as `Pending`; reserved quantity reflected immediately for the store. |
| FR-C4 | My reservations lists the buyer's reservations with All / Pending / Cancelled / Picked up filters and counts. | Buyer sees only their own reservations; each row shows code, store, qty × price, schedule, and amount. |
| FR-C5 | Buyer dashboard shows welcome copy, recent listings, and 2 most recent reservations. | Links to Browse and My reservations. |

### Epic D — Store

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-D1 | Store dashboard shows active listings, meals still available, reservations today, and recent reservations. | Metrics scoped to the logged-in store only. |
| FR-D2 | Store can create, edit, and delete its own listings. | Form fields per §8; store can never read/edit another store's listing. |
| FR-D3 | Store reservations page lists reservations with recipient/pickup details and allows **Mark as picked up** / **Mark as cancelled**. | Only own-store reservations; status updates; cancellation restores stock. |
| FR-D4 | Listing lifecycle is enforced. | Fully reserved → `SoldOut`; past `ExpiryAt` → `Expired`; both hidden from Browse. |

### Epic E — Platform

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-E1 | Every store/buyer page requires authentication and role authorization. | Direct URL access redirects or returns 403; cross-tenant reads blocked (IDOR test passes). |
| FR-E2 | Seed demo data (stores, listings, reservations in all three states). | Reproducible screenshots; one seed path. |
| FR-E3 | Server-side validation mirrors client-side validation. | Invalid model state never writes to the database; user-friendly messages. |

---

## 7. Screen Inventory (Figma traceability)

All screens are in Figma → page **Website** → Section 1.

> Visual reference (renders, section structure, tokens): [design/figma/README.md](design/figma/README.md).

| Screen | Frame ID | Access |
|---|---|---|
| Home page | `5626:7620` | Guest |
| Choose account role | `5626:8059` | Guest |
| Buyer sign up | `5626:7431` | Guest |
| Store registration | `5626:8258` | Guest |
| Log in | `5626:7416` | Guest |
| Browse food | `5626:7682` | Buyer |
| Food details | `5626:7747` | Buyer |
| Reservation checkout | `5626:7443` | Buyer |
| Reservation confirmation | `5626:7797` | Buyer |
| My reservations | `5626:7856` | Buyer |
| Buyer dashboard | `5626:8094` | Buyer |
| Store dashboard | `5626:7904` | Store |
| Store food listings | `5626:8144` | Store |
| Add / edit food listing | `5626:7978` | Store |
| Store reservations | `5626:8203` | Store |
| Our mission | `5626:7501` | Public |
| Help centre | `5626:7580` | Public |

---

## 8. Data Model & ERD Delta

Full schema, keys, and data dictionary: [ERD.md](ERD.md).

### 8.1 Required changes to the ERD (locked)

| # | Table | Change | Notes |
|---|---|---|---|
| 1 | `FoodListings` | **Add** `PickUpBy` — `TimeOnly` | Daily pickup window end. Required. |
| 2 | `FoodListings` | **Add** `PickUpFrom` — `TimeOnly` | Daily pickup window start. Required. |
| 3 | `FoodListings` | **Rename** `QuantityAvailable` → `QuantityReserved` | Units already reserved (starts at 0); available = `QuantityTotal − QuantityReserved`. |

**Why `TimeOnly` on listings but `DateTime` on reservations.** A listing's pickup window repeats daily until expiry ("Every day" in the UI), so only the time of day is meaningful. A reservation stores the concrete date + time it was scheduled for.

**Migration impact.** `InitialCreate` created the pickup columns as `datetime2`; `ChangePickUpByFrom` alters them to `time`, and `ChangeQuantityReserved` renames the quantity column. `AddCascadeDeleteToListingReservations` aligns the `Reservations → FoodListings` FK with the model's cascade delete. `Reservation.TotalAmount` is still declared `int` and must be changed to `decimal`.

### 8.2 `FoodListings` summary

| Column | Type | Constraints |
|---|---|---|
| `ListingId` | int | PK, identity |
| `StoreId` | int | FK → `Stores`, required, cascade delete |
| `FoodName` | nvarchar(150) | required |
| `Description` | nvarchar(1000) | required; carries what's included, cuisine, allergens |
| `QuantityTotal` | int | required, > 0 |
| `QuantityReserved` | int | required, ≥ 0, ≤ `QuantityTotal` |
| `OriginalPrice` | decimal(10,2) | required, > 0 |
| `DiscountedPrice` | decimal(10,2) | required, ≥ 0, < `OriginalPrice` |
| `PickUpFrom` | time | required |
| `PickUpBy` | time | required, > `PickUpFrom` |
| `Status` | nvarchar(20) | `Available` \| `Expired` \| `SoldOut` |
| `ExpiryAt` | datetime2 | required |
| `CreatedAt` | datetime2 | default `NowPh` |

### 8.3 `Reservations` summary

| Column | Type | Constraints |
|---|---|---|
| `ReservationId` | int | PK, identity |
| `ListingId` | int | FK → `FoodListings`, cascade delete |
| `BuyerId` | int | FK → `Buyers`, restrict delete |
| `QuantityReserved` | int | required, ≥ 1 |
| `TotalAmount` | decimal(10,2) | `= DiscountedPrice × QuantityReserved` (C# property must become `decimal`) |
| `PickUpCode` | nvarchar(12) | required, unique (planned index); `SYG-MMDD-NNN` |
| `PickUpFrom` / `PickUpBy` | datetime2 | required; concrete scheduled pickup |
| `Status` | nvarchar(20) | `Pending` \| `PickedUp` \| `Cancelled` |
| `CreatedAt` | datetime2 | default `NowPh` |
| `RecipientName` | nvarchar(max) | required |
| `RecipientPhone` | nvarchar(13) | required, PH format |
| `RecipientEmail` | nvarchar(max) | required, email format |

> **No `Category`, `Allergens`, `City`, or `ImageUrl` columns.** Allergens/cuisine live in `Description`; the location is `Store.Address`. Category filtering is deferred.

---

## 9. Business Rules

- **BR-01** One reservation = one listing. No cart.
- **BR-02** `QuantityTotal` = posted units; `QuantityReserved` = units already claimed; available = total − reserved.
- **BR-03** Reservation is atomic: re-check stock inside a transaction, reject if insufficient, and increment reserved. No overselling under concurrency.
- **BR-04** `SoldOut` when available reaches 0; `Expired` when `ExpiryAt` passes; both hidden from Browse.
- **BR-05** `PickUpFrom < PickUpBy`, and the final pickup must fall before `ExpiryAt`. No overnight windows.
- **BR-06** Payment is always in person at pickup; the platform never charges online.
- **BR-07** `TotalAmount = DiscountedPrice × QuantityReserved`; savings = `(OriginalPrice − DiscountedPrice) × QuantityReserved`.
- **BR-08** Discount % is computed from the two prices, not hardcoded.
- **BR-09** Pickup code: `SYG-` + MMDD + `-` + 3-digit sequence, unique, exactly 12 characters.
- **BR-10** Transitions: `Pending → PickedUp` or `Pending → Cancelled`. There is no `Confirmed` state.
- **BR-11** Cancelling a `Pending` reservation decrements `QuantityReserved` and restores availability (unless the listing is expired).
- **BR-12** Stores may act only on their own listings/reservations. A listing with **pending** reservations cannot be hard-deleted; the store must cancel those reservations first. Once every reservation is resolved (`Cancelled` or `PickedUp`), the listing may be deleted, and its reservation rows are removed with it (cascade). A listing-level expire/cancel action is out of scope for this release.
- **BR-13** Emails are unique per role table. Guests must register/login to view details or reserve.
- **BR-14** All timestamps use Philippine time (`DateTimeHelper.NowPh`).
- **BR-15** The location shown to buyers is `Store.Address`; allergens and cuisine are free text in `Description`.

---

## 10. Non-Functional Requirements

| ID | Area | Requirement |
|---|---|---|
| NFR-01 | Security | Passwords must be hashed (ASP.NET Core Identity or PBKDF2/bcrypt). Plaintext is release-blocking. |
| NFR-02 | Security | Role authorization on all controllers; CSRF on POSTs; store-scoped queries (no IDOR); HTTPS. |
| NFR-03 | Integrity | Transaction on reservation creation; unique index on `PickUpCode`; server-side range checks. |
| NFR-04 | Performance | Browse and dashboard render in under 2 seconds with 200 listings / 50 stores. |
| NFR-05 | Accessibility | WCAG 2.1 AA: semantic headings, labelled inputs, visible focus, contrast, keyboard-operable quantity stepper. |
| NFR-06 | Responsive | 1440 px desktop design; usable at 375 px (stacked cards, full-width forms). |
| NFR-07 | Reliability | Friendly error page; no unhandled exceptions on invalid input; expiry enforced on load. |
| NFR-08 | Maintainability | `ApplicationDbContext` injected via DI; no business logic in views; model data annotations. |

### 10.1 UX & UI Requirements

| ID | Requirement |
|---|---|
| UXR-01 | Every page uses one of three shells — **Guest**, **Buyer**, **Store** — selected by the signed-in role; guests never see authenticated navigation. |
| UXR-02 | Navigation shows only destinations the current role can access; the active section is visually indicated. |
| UXR-03 | The signed-in account name and **Logout** are reachable from every authenticated screen. Logout is a POST action. |
| UXR-04 | Global navigation and footer are implemented once per role and shared across all of that role's screens. |
| UXR-05 | Every list screen defines empty, loading, and error states. |
| UXR-06 | Layout follows the Figma at 1440 px and remains usable at 375 px (collapsible nav, stacked cards/forms). |
| UXR-07 | Forms show inline validation messages; failed submissions preserve entered values. |
| UXR-08 | Destructive actions (cancel reservation, delete listing) require explicit confirmation. |
| UXR-09 | Unimplemented links (e.g. "Forgot password?") are hidden rather than left as dead ends. |
| UXR-10 | Styling uses the vendored Bootstrap 5 kit (no CDN) so the demo works offline. |

---

## 11. Demo & Presentation Acceptance (Definition of Done)

**Product**
- [ ] Guest → role select → buyer sign-up → login → browse → details → reserve → confirmation → My reservations works end to end.
- [ ] Store → sign-up → create listing → see reservation → mark picked up / cancelled works end to end.
- [ ] All 17 screens are reachable and visually match the Figma at 1440 px; usable at 375 px.
- [ ] Empty, full, expired, and cancelled states render correctly.

**Engineering**
- [ ] `dotnet build` succeeds with no errors; runs via IIS Express or Kestrel.
- [ ] Migration applies to a fresh SQL Server database; the ERD delta is reflected.
- [ ] Seed data reproduces the screenshots.
- [ ] No oversell in the double-reservation test; codes are unique; cancellation restores stock.
- [ ] Passwords are hashed; cross-store access is blocked.

**Documentation / defence**
- [ ] TC-01, TC-02, and TC-03 pass with screenshots (TC-02 currently fails and must be fixed).
- [ ] ERD, migrations, and this PRD align; screenshots captured for the final paper.
- [ ] Live demo runs without console errors or manual database edits.

---

## 12. QA & Release Criteria

1. All P0 functional requirements pass; P1s pass or are formally deferred.
2. Documented tests: TC-01 login (pass), TC-02 invalid credentials (must pass), TC-03 list module accessible.
3. Critical-path tests: double-booking the last unit; cancellation restores stock; expired listing hidden; cross-store access blocked; password stored hashed; pickup code uniqueness.
4. Clean build, fresh migration, and seed data.
5. All 17 screens reachable and consistent with the design.

---

## 13. Risks & Assumptions

| Risk / Assumption | Impact | Mitigation |
|---|---|---|
| Self-serve stores, no admin verification | Fake or abusive stores | Manual review before demo; admin post-MVP |
| Plaintext passwords | Security failure | Hash before release |
| `TotalAmount` typed `int` | Wrong totals | Change to `decimal` |
| Migration history includes `datetime2` pickup columns | Model/DB drift if not applied | Apply all three migrations |
| No listing images | Empty cards | Placeholder block; uploads deferred |
| Description-only allergens | Not filterable | Accepted for MVP; structured field post-MVP |
| No notifications | Missed pickups | In-app status + pickup checklist |
| Overnight pickup windows | Broken schedules | Reject `PickUpBy ≤ PickUpFrom` |
| Food-safety liability | Reputational/legal | Disclaimers + store responsibility copy |

---

## 14. Resolved Decisions (signed off 11 December 2026)

| # | Decision |
|---|---|
| 1 | `QuantityReserved` = units already reserved; available = total − reserved; store form field relabelled "Total quantity". |
| 2 | Statuses are `Pending / PickedUp / Cancelled`; no `Confirmed`. |
| 3 | No category/allergen/city/image columns; allergens + cuisine in `Description`, location = `Store.Address`; category filters deferred. |
| 4 | Guests cannot open food details; register/login required. |
| 5 | Store-only cancellation in the MVP; buyer cancellation in the next review. |
| 6 | Admin deferred; store registration is self-serve. |

---

## 15. Release Plan

| Sprint | Dates | Deliverable |
|---|---|---|
| Sprint 3 (UI) | to 1 Dec | 17 Figma screens — done |
| Sprint 4 (MVP) | 2–6 Dec | Models, DbContext, migration, controllers/views |
| **Sprint 5 (Finalize)** | **7–13 Dec** | ERD delta + migration, auth/hashing, remaining screens, QA, docs |
| Sprint 6 (Deploy) | 14–15 Dec | Deployment, smoke test, demo data, final build |

---

## Appendix A — View map

| Route | View | Shell | Role |
|---|---|---|---|
| `/` | `Home/Index` | Guest | Public |
| `/Account/ChooseRole` | `Account/ChooseRole` | Guest | Public |
| `/Account/RegisterBuyer` · `RegisterStore` | `Account/Register*` | Guest | Public |
| `/Account/Login` | `Account/Login` | Guest | Public |
| `/Mission` · `/Help` | `Home/Mission`, `Home/HelpCentre` | Guest | Public |
| `/Food/Browse` | `Food/Browse` | Buyer | Buyer |
| `/Food/Details/{id}` | `Food/Details` | Buyer | Buyer |
| `/Reservation/Checkout` | `Reservation/Checkout` | Buyer | Buyer |
| `/Reservation/Confirmation/{id}` | `Reservation/Confirmation` | Buyer | Buyer |
| `/Reservation/MyReservations` | `Reservation/MyReservations` | Buyer | Buyer |
| `/Buyer/Dashboard` | `Buyer/Dashboard` | Buyer | Buyer |
| `/Store/Dashboard` | `Store/Dashboard` | Store | Store |
| `/Store/Listings` · `/Store/ListingForm` | `Store/Listings`, `ListingForm` | Store | Store |
| `/Store/Reservations` | `Store/Reservations` | Store | Store |

Shells are resolved per folder via `_ViewStart.cshtml`; each shell composes shared navbar and footer partials.

> The buyer-facing routes above are the target architecture. Today the listing details view is served at `/FoodListing/Details/{id}`; it moves to `/Food/Details/{id}` when `FoodController` is introduced.

---

## Appendix B — Traceability summary

| Epic | FRs | Screens | Verification |
|---|---|---|---|
| Accounts | A1–A5 | Role choice, Buyer/Store sign-up, Login | TC-01, TC-02, TC-03 |
| Discovery | B1–B4 | Home, Browse, Details, Mission/Help | Demo + empty-state checks |
| Reservation | C1–C5 | Details, Checkout, Confirmation, My reservations, Buyer dashboard | Double-book test, code uniqueness |
| Store | D1–D4 | Dashboard, Listings, Listing form, Reservations | Cancel-restores-stock, tenant isolation |
| Platform | E1–E3 | All | IDOR test, validation test, seed reproducibility |

Full issue-level traceability lives in the backlog (`FR → story → task → test`).
