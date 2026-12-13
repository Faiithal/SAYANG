# SAYANG — Entity Relationship Diagram & Data Dictionary

| | |
|---|---|
| **Project** | SAYANG: Surplus Allocation for Your Available Near-expiry Goods |
| **Database** | SQL Server (LocalDB for development) |
| **ORM** | Entity Framework Core 11 — code-first migrations |
| **Version** | 1.0 |
| **Last updated** | 11 Dec 2026 |

---

## 1. Entity relationship diagram

```mermaid
erDiagram
    STORES ||--o{ FOODLISTINGS : "posts"
    FOODLISTINGS ||--o{ RESERVATIONS : "receives"
    BUYERS ||--o{ RESERVATIONS : "places"

    STORES {
        int StoreId PK
        string Name
        string Address
        string Email UK
        string Password
        datetime CreatedAt
    }

    FOODLISTINGS {
        int ListingId PK
        int StoreId FK
        string FoodName
        string Description
        int QuantityTotal
        int QuantityReserved
        decimal OriginalPrice
        decimal DiscountedPrice
        time PickUpFrom
        time PickUpBy
        string Status
        datetime ExpiryAt
        datetime CreatedAt
    }

    RESERVATIONS {
        int ReservationId PK
        int ListingId FK
        int BuyerId FK
        int QuantityReserved
        decimal TotalAmount
        string PickUpCode
        datetime PickUpFrom
        datetime PickUpBy
        string Status
        datetime CreatedAt
        string RecipientName
        string RecipientPhone
        string RecipientEmail
    }

    BUYERS {
        int BuyerId PK
        string Name
        string Email UK
        string Password
        datetime CreatedAt
    }
```

### Relationships

| Relationship | Cardinality | Delete behaviour |
|---|---|---|
| `Stores` → `FoodListings` | one-to-many | Cascade |
| `FoodListings` → `Reservations` | one-to-many | Cascade |
| `Buyers` → `Reservations` | one-to-many | Restrict |

A store owns its listings; a listing receives many reservations; a buyer places many reservations. Deleting a listing cascades to its reservations, but the controller blocks the delete while any reservation is still `Pending`. Buyer deletion is restricted so reservation history is never silently removed with an account.

---

## 2. Tables

### 2.1 `Buyers`

| Column | Type | Null | Constraints | Notes |
|---|---|---|---|---|
| `BuyerId` | `int` | no | PK, identity | |
| `Name` | `nvarchar(max)` | no | required | Display name |
| `Email` | `nvarchar(450)` | no | required, **unique** | Login identifier |
| `Password` | `nvarchar(max)` | no | required | **Must be hashed before release** |
| `CreatedAt` | `datetime2` | no | default `NowPh` | |

### 2.2 `Stores`

| Column | Type | Null | Constraints | Notes |
|---|---|---|---|---|
| `StoreId` | `int` | no | PK, identity | |
| `Name` | `nvarchar(max)` | no | required | Store / branch name |
| `Address` | `nvarchar(max)` | no | required | Also used as the pickup location shown to buyers |
| `Email` | `nvarchar(450)` | no | required, **unique** | Login identifier |
| `Password` | `nvarchar(max)` | no | required | **Must be hashed before release** |
| `CreatedAt` | `datetime2` | no | default `NowPh` | |

### 2.3 `FoodListings`

| Column | Type | Null | Constraints | Notes |
|---|---|---|---|---|
| `ListingId` | `int` | no | PK, identity | |
| `StoreId` | `int` | no | FK → `Stores.StoreId`, cascade | |
| `FoodName` | `nvarchar(150)` | no | required | |
| `Description` | `nvarchar(1000)` | no | required | Carries what's included, cuisine, and allergen free text |
| `QuantityTotal` | `int` | no | `> 0` | Total units posted |
| `QuantityReserved` | `int` | no | `>= 0`, `<= QuantityTotal` | Units already claimed; available = total − reserved |
| `OriginalPrice` | `decimal(10,2)` | no | `> 0` | Reference price |
| `DiscountedPrice` | `decimal(10,2)` | no | `>= 0`, `< OriginalPrice` | Surplus price |
| `PickUpFrom` | `time` | no | required | Daily pickup window start |
| `PickUpBy` | `time` | no | required, `> PickUpFrom` | Daily pickup window end |
| `Status` | `nvarchar(20)` | no | `Available` \| `Expired` \| `SoldOut` | Stored as string |
| `ExpiryAt` | `datetime2` | no | required | Food expiry |
| `CreatedAt` | `datetime2` | no | default `NowPh` | |

### 2.4 `Reservations`

| Column | Type | Null | Constraints | Notes |
|---|---|---|---|---|
| `ReservationId` | `int` | no | PK, identity | |
| `ListingId` | `int` | no | FK → `FoodListings.ListingId`, cascade | |
| `BuyerId` | `int` | no | FK → `Buyers.BuyerId`, restrict | |
| `QuantityReserved` | `int` | no | `>= 1` | Units claimed by this reservation |
| `TotalAmount` | `decimal(10,2)` | no | `= DiscountedPrice × QuantityReserved` | **C# property is currently `int` — fix to `decimal`** |
| `PickUpCode` | `nvarchar(12)` | no | required; **unique (planned index)** | Format `SYG-MMDD-NNN` (12 chars) |
| `PickUpFrom` | `datetime2` | no | required | Concrete scheduled pickup start |
| `PickUpBy` | `datetime2` | no | required | Concrete scheduled pickup end |
| `Status` | `nvarchar(20)` | no | `Pending` \| `PickedUp` \| `Cancelled` | Stored as string |
| `CreatedAt` | `datetime2` | no | default `NowPh` | |
| `RecipientName` | `nvarchar(max)` | no | required | Person collecting |
| `RecipientPhone` | `nvarchar(13)` | no | required, PH format | |
| `RecipientEmail` | `nvarchar(max)` | no | required, email format | |

---

## 3. Enums

### `ListingStatus`

| Value | Meaning | Visibility |
|---|---|---|
| `Available` | Reservable | Shown in Browse |
| `Expired` | Past `ExpiryAt` | Hidden |
| `SoldOut` | No units remaining | Hidden |

### `ReservationStatus`

| Value | Meaning |
|---|---|
| `Pending` | Reserved, not yet collected |
| `PickedUp` | Collected and paid in person |
| `Cancelled` | Cancelled by the store; stock restored |

There is **no `Confirmed` state** in the MVP. A reservation stays `Pending` until pickup or cancellation.

---

## 4. Indexes

| Index | Table | Columns | Unique |
|---|---|---|---|
| `PK_Buyers` | `Buyers` | `BuyerId` | yes (PK) |
| `IX_Buyers_Email` | `Buyers` | `Email` | **yes** |
| `PK_Stores` | `Stores` | `StoreId` | yes (PK) |
| `IX_Stores_Email` | `Stores` | `Email` | **yes** |
| `PK_FoodListings` | `FoodListings` | `ListingId` | yes (PK) |
| `IX_FoodListings_StoreId` | `FoodListings` | `StoreId` | no |
| `PK_Reservations` | `Reservations` | `ReservationId` | yes (PK) |
| `IX_Reservations_ListingId` | `Reservations` | `ListingId` | no |
| `IX_Reservations_BuyerId` | `Reservations` | `BuyerId` | no |

> The unique index on `PickUpCode` is planned alongside the reservation feature.

---

## 5. Migration history

| Migration | Purpose |
|---|---|
| `20261207055531_InitialCreate` | Creates `Buyers`, `Stores`, `FoodListings`, `Reservations`, keys, FKs, unique email indexes. |
| `20261207104309_ChangePickUpByFrom` | Alters `FoodListings.PickUpFrom` and `PickUpBy` from `datetime2` to `time` (`TimeOnly`). |
| `20261207104510_ChangeQuantityReserved` | Renames `FoodListings.QuantityAvailable` to `QuantityReserved`. |

Apply with:

```powershell
dotnet ef database update --project SAYANG.Web --startup-project SAYANG.Web
```

---

## 6. Design notes

### Why `TimeOnly` on listings, `DateTime` on reservations

A listing's pickup window **repeats daily until expiry**, so only the time of day is meaningful (`PickUpFrom`, `PickUpBy` as `time`). When a buyer reserves, the system snapshots the **specific date + time** of that pickup into `Reservations.PickUpFrom` / `PickUpBy` (`datetime2`). This keeps the listing template reusable without losing the concrete schedule of each reservation.

### `QuantityReserved` semantics

- `QuantityTotal` is what the store posts.
- `QuantityReserved` starts at `0` and **increments** when a reservation is created.
- Available stock = `QuantityTotal − QuantityReserved`.
- The store form's "Available quantity" field is relabelled **"Total quantity"** to match this meaning.

### Deliberately omitted columns

The MVP does not store `Category`, `Allergens`, `City`, or `ImageUrl`. Allergens and cuisine are free text in `Description`; the city is part of `Store.Address`. Category filtering is deferred to a later review.

### Known schema issues

- `Reservation.TotalAmount` is `int` in C# but `decimal(10,2)` in SQL. Change the property to `decimal` and regenerate the migration.
- Passwords are currently plain `string` columns. Hashing must be introduced before the application is considered releasable.
