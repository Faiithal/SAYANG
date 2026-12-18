using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Reflection;

namespace SAYANG.Web.Tests;

// Buyer dashboard: only the signed-in buyer's data, capped lists, and clean empty states.
[TestFixture]
public class BuyerControllerTests
{
    private ApplicationDbContext _db = null!;

    [SetUp]
    public void SetUp()
    {
        // Fresh InMemory database per test so rows never leak between tests
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new ApplicationDbContext(options);
        SeedData(_db);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void BuyerController_RequiresBuyerRole()
    {
        var authorize = typeof(BuyerController).GetCustomAttribute<AuthorizeAttribute>(inherit: true);

        Assert.That(authorize?.Roles, Is.EqualTo("Buyer"));
    }

    // The 4 newest available listings come back; sold out, expired and empty ones are skipped.
    [Test]
    public async Task Dashboard_ReturnsFourNewestAvailableListings()
    {
        var view = await CreateController(1).Dashboard() as ViewResult;

        var model = view!.Model as List<FoodListing>;
        Assert.Multiple(() =>
        {
            Assert.That(model, Has.Count.EqualTo(4));
            Assert.That(model!.Select(l => l.ListingId), Is.EqualTo(new[] { 5, 4, 3, 2 }));
        });
    }

    // The welcome copy reads the buyer row matching the claim.
    [Test]
    public async Task Dashboard_SetsBuyerName()
    {
        var view = await CreateController(1).Dashboard() as ViewResult;

        Assert.That(view!.ViewData["BuyerName"], Is.EqualTo("Ana Santos"));
    }

    // Only the signed-in buyer's reservations come back, 2 newest first.
    [Test]
    public async Task Dashboard_ReturnsOnlyOwnTwoNewestReservations()
    {
        var view = await CreateController(1).Dashboard() as ViewResult;

        var recent = view!.ViewData["RecentReservations"] as List<Reservation>;
        Assert.Multiple(() =>
        {
            Assert.That(recent, Has.Count.EqualTo(2));
            Assert.That(recent!.All(r => r.BuyerId == 1), Is.True);
            Assert.That(recent.Select(r => r.PickUpCode), Is.EqualTo(new[] { "SYG-B1-001", "SYG-B1-002" }));
        });
    }

    // A buyer with no data still gets empty lists, not an error.
    [Test]
    public async Task Dashboard_EmptyData_ReturnsEmptyLists()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var emptyDb = new ApplicationDbContext(options);
        emptyDb.Buyers.Add(new Buyer { BuyerId = 1, Name = "Ana Santos", Email = "ana@example.com", Password = "x", CreatedAt = DateTimeHelper.NowPh });
        emptyDb.SaveChanges();

        var controller = new BuyerController(emptyDb)
        {
            ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(1, "Buyer") }
        };

        var view = await controller.Dashboard() as ViewResult;

        Assert.Multiple(() =>
        {
            Assert.That(view!.Model as List<FoodListing>, Is.Empty);
            Assert.That(view.ViewData["RecentReservations"] as List<Reservation>, Is.Empty);
        });
    }

    // An unknown buyer id or an unusable claim is rejected.
    [Test]
    public async Task Dashboard_ForbidsUnknownBuyer()
    {
        Assert.That(await CreateController(999).Dashboard(), Is.InstanceOf<ForbidResult>());
    }

    [Test]
    public async Task Dashboard_ForbidsMissingBuyerClaim()
    {
        var controller = new BuyerController(_db)
        {
            ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(0, "Buyer") }
        };

        Assert.That(await controller.Dashboard(), Is.InstanceOf<ForbidResult>());
    }

    // ---------------- Helpers ----------------

    private BuyerController CreateController(int buyerId)
    {
        return new BuyerController(_db)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = TestAuth.CreateHttpContext(buyerId, "Buyer")
            }
        };
    }

    private static void SeedData(ApplicationDbContext db)
    {
        var now = DateTimeHelper.NowPh;

        db.Buyers.AddRange(
            new Buyer { BuyerId = 1, Name = "Ana Santos", Email = "ana@example.com", Password = "x", CreatedAt = now },
            new Buyer { BuyerId = 2, Name = "Marco Reyes", Email = "marco@example.com", Password = "x", CreatedAt = now });

        db.Stores.Add(new Store { StoreId = 1, Name = "Lutong Bahay Kitchen", Address = "Manila", Email = "lutongbahay@example.com", Password = "x", CreatedAt = now });

        // Five available listings with increasing CreatedAt, plus the three states that must be hidden
        db.FoodListings.AddRange(
            Listing(1, "Sisig 1", ListingStatus.Available, 5, 1, now.AddDays(3), now.AddMinutes(-5)),
            Listing(2, "Sisig 2", ListingStatus.Available, 5, 1, now.AddDays(3), now.AddMinutes(-4)),
            Listing(3, "Sisig 3", ListingStatus.Available, 5, 1, now.AddDays(3), now.AddMinutes(-3)),
            Listing(4, "Sisig 4", ListingStatus.Available, 5, 1, now.AddDays(3), now.AddMinutes(-2)),
            Listing(5, "Sisig 5", ListingStatus.Available, 5, 1, now.AddDays(3), now.AddMinutes(-1)),
            Listing(6, "Sold out", ListingStatus.SoldOut, 5, 5, now.AddDays(3), now.AddMinutes(-6)),
            Listing(7, "Expired", ListingStatus.Expired, 5, 1, now.AddDays(-1), now.AddMinutes(-7)),
            Listing(8, "No stock", ListingStatus.Available, 5, 5, now.AddDays(3), now.AddMinutes(-8)));

        // Buyer 1 owns three reservations; buyer 2 owns a newer one that must not leak in
        db.Reservations.AddRange(
            Reservation(1, 1, "SYG-B1-001", now.AddHours(-1)),
            Reservation(1, 1, "SYG-B1-002", now.AddHours(-2)),
            Reservation(1, 1, "SYG-B1-003", now.AddHours(-3)),
            Reservation(2, 2, "SYG-B2-001", now.AddMinutes(-5)));

        db.SaveChanges();
    }

    private static FoodListing Listing(int id, string name, ListingStatus status, int total, int reserved, DateTime expiry, DateTime createdAt) => new()
    {
        ListingId = id,
        StoreId = 1,
        FoodName = name,
        Description = name,
        QuantityTotal = total,
        QuantityReserved = reserved,
        OriginalPrice = 240m,
        DiscountedPrice = 120m,
        PickUpFrom = new TimeOnly(17, 0),
        PickUpBy = new TimeOnly(19, 0),
        Status = status,
        ExpiryAt = expiry,
        CreatedAt = createdAt
    };

    private static Reservation Reservation(int listingId, int buyerId, string code, DateTime createdAt) => new()
    {
        ListingId = listingId,
        BuyerId = buyerId,
        QuantityReserved = 1,
        TotalAmount = 120m,
        PickUpCode = code,
        PickUpFrom = DateTimeHelper.NowPh.AddHours(2),
        PickUpBy = DateTimeHelper.NowPh.AddHours(4),
        Status = ReservationStatus.Pending,
        CreatedAt = createdAt,
        RecipientName = "Ana Santos",
        RecipientPhone = "09170000024",
        RecipientEmail = "buyer@example.com"
    };
}