using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Reflection;

namespace SAYANG.Web.Tests;

// Store reservation management: ownership scoping, the two allowed transitions and stock restore.
[TestFixture]
public class StoreControllerTests
{
    private DbContextOptions<ApplicationDbContext> _options = null!;
    private ApplicationDbContext _db = null!;

    [SetUp]
    public void SetUp()
    {
        // The actions open a Serializable transaction, which InMemory ignores; suppress the warning
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _db = new ApplicationDbContext(_options);
        SeedData(_db);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void StoreController_RequiresStoreRole()
    {
        var authorize = typeof(StoreController)
            .GetCustomAttribute<AuthorizeAttribute>(inherit: true);

        Assert.That(authorize?.Roles, Is.EqualTo("Store"));
    }

    // ---------------- Reservations list ----------------

    // Only rows from listings owned by the signed-in store come back.
    [Test]
    public async Task Reservations_ReturnsOnlyOwnStoresReservations()
    {
        var view = await CreateController(1).Reservations() as ViewResult;

        var model = view!.Model as List<Reservation>;
        Assert.That(model, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(model!, Has.Count.EqualTo(5));
            Assert.That(model!.Any(r => r.PickUpCode == "SYG-OTHER-001"), Is.False);
        });
    }

    // Stat cards count every row for the store.
    [Test]
    public async Task Reservations_CountsEachStatus()
    {
        var view = await CreateController(1).Reservations() as ViewResult;

        Assert.Multiple(() =>
        {
            Assert.That(view!.ViewData["TotalCount"], Is.EqualTo(5));
            Assert.That(view.ViewData["PendingCount"], Is.EqualTo(3));
            Assert.That(view.ViewData["PickedUpCount"], Is.EqualTo(1));
            Assert.That(view.ViewData["CancelledCount"], Is.EqualTo(1));
        });
    }

    // Pending work is listed first, resolved rows last.
    [Test]
    public async Task Reservations_ListsPendingRowsFirst()
    {
        var view = await CreateController(1).Reservations() as ViewResult;

        var model = (List<Reservation>)view!.Model!;
        Assert.Multiple(() =>
        {
            Assert.That(model.Take(3).All(r => r.Status == ReservationStatus.Pending), Is.True);
            Assert.That(model.Skip(3).All(r => r.Status != ReservationStatus.Pending), Is.True);
        });
    }

    // ---------------- MarkPickedUp ----------------

    // Pending -> PickedUp, and the stock counter is untouched.
    [Test]
    public async Task MarkPickedUp_SetsPickedUpAndLeavesStockAlone()
    {
        var reservation = PendingSisig();

        var result = await CreateController(1).MarkPickedUp(reservation.ReservationId);

        using var verifyDb = CreateDbContext();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(verifyDb.Reservations.Single(r => r.ReservationId == reservation.ReservationId).Status,
                Is.EqualTo(ReservationStatus.PickedUp));
            Assert.That(verifyDb.FoodListings.Single(l => l.ListingId == 1).QuantityReserved, Is.EqualTo(2));
        });
    }

    // A cancelled reservation cannot be moved.
    [Test]
    public async Task MarkPickedUp_LeavesCancelledReservationAlone()
    {
        var cancelled = _db.Reservations.Single(r => r.PickUpCode == "SYG-CANCELLED-1");

        var result = await CreateController(1).MarkPickedUp(cancelled.ReservationId);

        using var verifyDb = CreateDbContext();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(verifyDb.Reservations.Single(r => r.ReservationId == cancelled.ReservationId).Status,
                Is.EqualTo(ReservationStatus.Cancelled));
        });
    }

    // ---------------- Cancel ----------------

    // Cancelling returns the held quantity and reopens a sold-out listing.
    [Test]
    public async Task Cancel_RestoresStockAndReopensSoldOutListing()
    {
        var soldOut = _db.Reservations.Single(r => r.PickUpCode == "SYG-SOLDOUT-01");

        var result = await CreateController(1).Cancel(soldOut.ReservationId);

        using var verifyDb = CreateDbContext();
        var listing = verifyDb.FoodListings.Single(l => l.ListingId == 3);
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(verifyDb.Reservations.Single(r => r.ReservationId == soldOut.ReservationId).Status,
                Is.EqualTo(ReservationStatus.Cancelled));
            Assert.That(listing.QuantityReserved, Is.EqualTo(2));
            Assert.That(listing.Status, Is.EqualTo(ListingStatus.Available));
        });
    }

    // Stock is still returned for an expired listing, but its status stays Expired.
    [Test]
    public async Task Cancel_KeepsExpiredListingExpired()
    {
        var expired = _db.Reservations.Single(r => r.PickUpCode == "SYG-EXPIRED-1");

        await CreateController(1).Cancel(expired.ReservationId);

        using var verifyDb = CreateDbContext();
        var listing = verifyDb.FoodListings.Single(l => l.ListingId == 4);
        Assert.Multiple(() =>
        {
            Assert.That(listing.QuantityReserved, Is.EqualTo(2));
            Assert.That(listing.Status, Is.EqualTo(ListingStatus.Expired));
        });
    }

    // Another store's reservation is invisible, so the action 404s and changes nothing.
    [Test]
    public async Task Cancel_ReturnsNotFound_ForAnotherStoresReservation()
    {
        var foreign = _db.Reservations.Single(r => r.PickUpCode == "SYG-OTHER-001");

        var result = await CreateController(1).Cancel(foreign.ReservationId);

        using var verifyDb = CreateDbContext();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            Assert.That(verifyDb.Reservations.Single(r => r.ReservationId == foreign.ReservationId).Status,
                Is.EqualTo(ReservationStatus.Pending));
        });
    }

    // Unknown ids 404 rather than throwing.
    [Test]
    public async Task MarkPickedUp_ReturnsNotFound_ForUnknownId()
    {
        Assert.That(await CreateController(1).MarkPickedUp(999), Is.InstanceOf<NotFoundResult>());
    }

    // ---------------- Dashboard ----------------

    // Active listing count and meals available cover only the signed-in store's active listings.
    [Test]
    public async Task Dashboard_ShowsOnlyOwnStoresActiveListingsAndStats()
    {
        var view = await CreateController(1).Dashboard() as ViewResult;

        var model = view!.Model as List<FoodListing>;
        Assert.Multiple(() =>
        {
            Assert.That(model, Has.Count.EqualTo(1));
            Assert.That(model![0].FoodName, Is.EqualTo("Sizzling sisig rice meal"));
            Assert.That(view.ViewData["ActiveListingCount"], Is.EqualTo(1));
            Assert.That(view.ViewData["MealsAvailable"], Is.EqualTo(3));
            Assert.That(view.ViewData["StoreName"], Is.EqualTo("Lutong Bahay Kitchen"));
        });
    }

    // Reservations today uses PickUpFrom (not CreatedAt), scoped to this store, cancelled excluded.
    [Test]
    public async Task Dashboard_ReservationsToday_UsesPickUpFromDate()
    {
        var today = DateTimeHelper.NowPh.Date;

        // Booked yesterday for pickup today: must count (proves CreatedAt is ignored)
        _db.Reservations.Add(Reservation(1, 1, ReservationStatus.Pending, "SYG-YSTRD-01",
            today.AddHours(15), 1, "Ana Santos", today.AddDays(-1).AddHours(9)));
        // Booked today for pickup tomorrow: must not count
        _db.Reservations.Add(Reservation(1, 1, ReservationStatus.Pending, "SYG-TMRW-001",
            today.AddDays(1).AddHours(9), 1, "Ana Santos", today.AddHours(1)));
        await _db.SaveChangesAsync();

        var view = await CreateController(1).Dashboard() as ViewResult;

        // Seed has 4 (pending + picked-up today, store 1); cancelled and other-store rows excluded
        Assert.That(view!.ViewData["ReservationsToday"], Is.EqualTo(5));
    }

    // Recent reservations are the 2 newest for this store, even though another store has a newer one.
    [Test]
    public async Task Dashboard_RecentReservations_ReturnsTwoNewestForOwnStore()
    {
        var view = await CreateController(1).Dashboard() as ViewResult;

        var recent = view!.ViewData["RecentReservations"] as List<Reservation>;
        Assert.Multiple(() =>
        {
            Assert.That(recent, Has.Count.EqualTo(2));
            Assert.That(recent!.Select(r => r.PickUpCode), Is.EqualTo(new[] { "SYG-SISIG-001", "SYG-SISIG-002" }));
        });
    }

    // A store with no listings gets empty lists and zero stats instead of an error.
    [Test]
    public async Task Dashboard_EmptyStore_ReturnsEmptyListsAndZeroStats()
    {
        var view = await CreateController(3).Dashboard() as ViewResult;

        Assert.Multiple(() =>
        {
            Assert.That(view!.Model as List<FoodListing>, Is.Empty);
            Assert.That(view.ViewData["ActiveListingCount"], Is.EqualTo(0));
            Assert.That(view.ViewData["MealsAvailable"], Is.EqualTo(0));
            Assert.That(view.ViewData["ReservationsToday"], Is.EqualTo(0));
            Assert.That(view.ViewData["RecentReservations"] as List<Reservation>, Is.Empty);
        });
    }

    // An unknown store id or an unusable claim is rejected.
    [Test]
    public async Task Dashboard_ForbidsUnknownStore()
    {
        Assert.That(await CreateController(999).Dashboard(), Is.InstanceOf<ForbidResult>());
    }

    [Test]
    public async Task Dashboard_ForbidsMissingStoreClaim()
    {
        var controller = new StoreController(_db)
        {
            ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(0, "Store") }
        };

        Assert.That(await controller.Dashboard(), Is.InstanceOf<ForbidResult>());
    }

    // ---------------- Helpers ----------------

    private Reservation PendingSisig() =>
        _db.Reservations.Single(r => r.PickUpCode == "SYG-SISIG-001");

    private StoreController CreateController(int storeId)
    {
        var httpContext = TestAuth.CreateHttpContext(storeId, "Store");

        return new StoreController(_db)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            // In a real request TempData comes from the DI container; the no-op provider below
            // stands in for it so the POST actions stay unit-testable
            TempData = new TempDataDictionary(httpContext, new NoOpTempDataProvider())
        };
    }

    private ApplicationDbContext CreateDbContext() => new(_options);

    private static void SeedData(ApplicationDbContext db)
    {
        var now = DateTimeHelper.NowPh;
        var today = now.Date;

        db.Stores.AddRange(
            new Store { StoreId = 1, Name = "Lutong Bahay Kitchen", Address = "Manila", Email = "lutongbahay@example.com", Password = "x", CreatedAt = now },
            new Store { StoreId = 2, Name = "The Daily Bread", Address = "Manila", Email = "dailybread@example.com", Password = "x", CreatedAt = now },
            new Store { StoreId = 3, Name = "Empty Store", Address = "Manila", Email = "empty@example.com", Password = "x", CreatedAt = now });

        db.Buyers.AddRange(
            new Buyer { BuyerId = 1, Name = "Ana Santos", Email = "ana@example.com", Password = "x", CreatedAt = now },
            new Buyer { BuyerId = 2, Name = "Marco Reyes", Email = "marco@example.com", Password = "x", CreatedAt = now });

        db.FoodListings.AddRange(
            Listing(1, 1, "Sizzling sisig rice meal", 5, 2, ListingStatus.Available, now.AddDays(3)),
            Listing(2, 2, "Freshly baked pastry box", 5, 1, ListingStatus.Available, now.AddDays(3)),
            Listing(3, 1, "Sold-out sisig tray", 3, 3, ListingStatus.SoldOut, now.AddDays(3)),
            Listing(4, 1, "Expired pastry box", 3, 3, ListingStatus.Expired, now.AddDays(-1)));

        db.Reservations.AddRange(
            Reservation(1, 1, ReservationStatus.Pending, "SYG-SISIG-001", today.AddHours(9), 2, "Ana Santos", now.AddHours(-1)),
            Reservation(1, 2, ReservationStatus.PickedUp, "SYG-SISIG-002", today.AddHours(10), 1, "Marco Reyes", now.AddHours(-2)),
            Reservation(2, 1, ReservationStatus.Pending, "SYG-OTHER-001", today.AddHours(11), 1, "Ana Santos", now.AddMinutes(-30)),
            Reservation(3, 1, ReservationStatus.Pending, "SYG-SOLDOUT-01", today.AddHours(12), 1, "Ana Santos", now.AddHours(-3)),
            Reservation(4, 1, ReservationStatus.Pending, "SYG-EXPIRED-1", today.AddHours(13), 1, "Ana Santos", now.AddHours(-4)),
            Reservation(1, 2, ReservationStatus.Cancelled, "SYG-CANCELLED-1", today.AddHours(14), 1, "Marco Reyes", now.AddHours(-5)));

        db.SaveChanges();
    }

    private static FoodListing Listing(int listingId, int storeId, string foodName, int total, int reserved, ListingStatus status, DateTime expiry) => new()
    {
        ListingId = listingId,
        StoreId = storeId,
        FoodName = foodName,
        Description = foodName,
        QuantityTotal = total,
        QuantityReserved = reserved,
        OriginalPrice = 240m,
        DiscountedPrice = 120m,
        PickUpFrom = new TimeOnly(17, 0),
        PickUpBy = new TimeOnly(19, 0),
        Status = status,
        ExpiryAt = expiry,
        CreatedAt = DateTimeHelper.NowPh
    };

    private static Reservation Reservation(int listingId, int buyerId, ReservationStatus status, string code, DateTime pickUpFrom, int quantity, string recipient, DateTime createdAt) => new()
    {
        ListingId = listingId,
        BuyerId = buyerId,
        QuantityReserved = quantity,
        TotalAmount = 120m * quantity,
        PickUpCode = code,
        PickUpFrom = pickUpFrom,
        PickUpBy = pickUpFrom.AddHours(2),
        Status = status,
        CreatedAt = createdAt,
        RecipientName = recipient,
        RecipientPhone = "09170000024",
        RecipientEmail = "buyer@example.com"
    };

    // Minimal provider: writes are accepted, reads come back empty.
    private sealed class NoOpTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
