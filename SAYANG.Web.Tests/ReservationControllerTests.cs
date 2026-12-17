using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Reflection;

namespace SAYANG.Web.Tests;

// Buyer reservation history: ownership scoping, status filters and counts.
[TestFixture]
public class ReservationControllerTests
{
    private DbContextOptions<ApplicationDbContext> _options = null!;
    private ApplicationDbContext _db = null!;

    [SetUp]
    public void SetUp()
    {
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new ApplicationDbContext(_options);
        SeedData(_db);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void ReservationController_RequiresBuyerRole()
    {
        var authorize = typeof(ReservationController)
            .GetCustomAttribute<AuthorizeAttribute>(inherit: true);

        Assert.That(authorize?.Roles, Is.EqualTo("Buyer"));
    }

    // Ana (buyer 1) owns three rows; Juan's pending row must not appear.
    [Test]
    public async Task MyReservations_ReturnsOnlySignedInBuyersReservations()
    {
        var view = await CreateController(1).MyReservations(null) as ViewResult;

        var model = view!.Model as List<Reservation>;
        Assert.That(model, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(model!, Has.Count.EqualTo(3));
            Assert.That(model!.All(r => r.BuyerId == 1), Is.True);
        });
    }

    // Each filter returns only that status.
    [TestCase("Pending", ReservationStatus.Pending)]
    [TestCase("Cancelled", ReservationStatus.Cancelled)]
    [TestCase("PickedUp", ReservationStatus.PickedUp)]
    public async Task MyReservations_FiltersByStatus(string status, ReservationStatus expected)
    {
        var view = await CreateController(1).MyReservations(status) as ViewResult;

        var model = (List<Reservation>)view!.Model!;
        Assert.Multiple(() =>
        {
            Assert.That(model, Is.Not.Empty);
            Assert.That(model.All(r => r.Status == expected), Is.True);
        });
    }

    // Counts describe the full set, not the filtered one.
    [Test]
    public async Task MyReservations_KeepsCountsWhenAFilterIsApplied()
    {
        var view = await CreateController(1).MyReservations("Pending") as ViewResult;

        Assert.Multiple(() =>
        {
            Assert.That(view!.ViewData["AllCount"], Is.EqualTo(3));
            Assert.That(view.ViewData["PendingCount"], Is.EqualTo(1));
            Assert.That(view.ViewData["CancelledCount"], Is.EqualTo(1));
            Assert.That(view.ViewData["PickedUpCount"], Is.EqualTo(1));
        });
    }

    // A junk query string behaves like All instead of failing.
    [Test]
    public async Task MyReservations_TreatsUnknownStatusAsAll()
    {
        var view = await CreateController(1).MyReservations("not-a-status") as ViewResult;

        Assert.That((List<Reservation>)view!.Model!, Has.Count.EqualTo(3));
    }

    // No claim means no data.
    [Test]
    public async Task MyReservations_ReturnsForbid_WhenTheClaimIsMissing()
    {
        var controller = new ReservationController(_db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        Assert.That(await controller.MyReservations(null), Is.InstanceOf<ForbidResult>());
    }

    // ---------------- Helpers ----------------

    private ReservationController CreateController(int buyerId)
    {
        var controller = new ReservationController(_db);
        controller.ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(buyerId, "Buyer") };
        return controller;
    }

    private static void SeedData(ApplicationDbContext db)
    {
        var now = DateTimeHelper.NowPh;

        db.Stores.AddRange(
            new Store { StoreId = 1, Name = "Lutong Bahay Kitchen", Address = "Manila", Email = "lutongbahay@example.com", Password = "x", CreatedAt = now },
            new Store { StoreId = 2, Name = "The Daily Bread", Address = "Manila", Email = "dailybread@example.com", Password = "x", CreatedAt = now });

        db.Buyers.AddRange(
            new Buyer { BuyerId = 1, Name = "Ana Santos", Email = "ana@example.com", Password = "x", CreatedAt = now },
            new Buyer { BuyerId = 2, Name = "Juan Dela Cruz", Email = "juan@example.com", Password = "x", CreatedAt = now });

        db.FoodListings.AddRange(
            Listing(1, 1, "Sizzling sisig rice meal", 120m, now),
            Listing(2, 2, "Freshly baked pastry box", 90m, now));

        db.Reservations.AddRange(
            Reservation(1, 1, ReservationStatus.Pending, "SYG-1128-024", now.AddHours(17), 2),
            Reservation(2, 1, ReservationStatus.Cancelled, "SYG-1128-025", now.AddHours(18), 1),
            Reservation(1, 1, ReservationStatus.PickedUp, "SYG-1127-018", now.AddDays(-1).AddHours(19), 1),
            Reservation(1, 2, ReservationStatus.Pending, "SYG-1128-030", now.AddHours(17), 1));

        db.SaveChanges();
    }

    private static FoodListing Listing(int listingId, int storeId, string foodName, decimal price, DateTime now) => new()
    {
        ListingId = listingId,
        StoreId = storeId,
        FoodName = foodName,
        Description = foodName,
        QuantityTotal = 5,
        QuantityReserved = 0,
        OriginalPrice = price * 2,
        DiscountedPrice = price,
        PickUpFrom = new TimeOnly(17, 0),
        PickUpBy = new TimeOnly(19, 0),
        Status = ListingStatus.Available,
        ExpiryAt = now.AddDays(3),
        CreatedAt = now
    };

    private static Reservation Reservation(int listingId, int buyerId, ReservationStatus status, string code, DateTime pickUpFrom, int quantity) => new()
    {
        ListingId = listingId,
        BuyerId = buyerId,
        QuantityReserved = quantity,
        TotalAmount = 120m * quantity,
        PickUpCode = code,
        PickUpFrom = pickUpFrom,
        PickUpBy = pickUpFrom.AddHours(2),
        Status = status,
        CreatedAt = DateTimeHelper.NowPh,
        RecipientName = buyerId == 1 ? "Ana Santos" : "Juan Dela Cruz",
        RecipientPhone = "09171234567",
        RecipientEmail = buyerId == 1 ? "ana@example.com" : "juan@example.com"
    };
}
