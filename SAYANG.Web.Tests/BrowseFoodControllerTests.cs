using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Globalization;
using System.Reflection;
using System.Security.Claims;

namespace SAYANG.Web.Tests;

// Validation suite for the buyer-facing browse/reserve/receipt flow.
// Test data mirrors the seed data in SAYANG.Web/Program.cs.
[TestFixture]
public class BrowseFoodControllerTests
{
    private const string SisigName = "Sizzling sisig rice meal";
    private const string PastryName = "Freshly baked pastry box";
    private const string SisigStore = "Lutong Bahay Kitchen";
    private const string PastryStore = "The Daily Bread";

    // 13 characters, matching Reservation.RecipientPhone's MaxLength.
    private const string ValidPhone = "+639171234567";
    private const string ValidEmail = "ana@example.com";

    private DbContextOptions<ApplicationDbContext> _options = null!;
    private ApplicationDbContext _db = null!;

    // Fresh in-memory database seeded with the project's sample store, buyer and listings.
    [SetUp]
    public void SetUp()
    {
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _db = new ApplicationDbContext(_options);
        SeedProjectData(_db);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void BrowseFoodController_RequiresBuyerRole()
    {
        var authorize = typeof(BrowseFoodController)
            .GetCustomAttribute<AuthorizeAttribute>(inherit: true);

        Assert.That(authorize?.Roles, Is.EqualTo("Buyer"));
    }

    // ---------------- Index ----------------

    // Both sample listings are available and ordered by store, then food name.
    [Test]
    public async Task Index_ReturnsProjectListingsOrderedByStoreThenFoodName()
    {
        var view = await CreateController().Index() as ViewResult;

        Assert.That(view, Is.Not.Null);
        Assert.That(
            (view!.Model as IEnumerable<FoodListing>)!.Select(l => $"{l.Store.Name}/{l.FoodName}"),
            Is.EqualTo(new[] { $"{SisigStore}/{SisigName}", $"{PastryStore}/{PastryName}" }));
    }

    // A sold-out listing disappears from the catalog.
    [Test]
    public async Task Index_ExcludesSoldOutListings()
    {
        var pastry = GetPastry();
        pastry.Status = ListingStatus.SoldOut;
        _db.SaveChanges();

        var view = await CreateController().Index() as ViewResult;

        Assert.That(view, Is.Not.Null);
        Assert.That(
            (view!.Model as IEnumerable<FoodListing>)!.Select(l => l.FoodName),
            Is.EquivalentTo(new[] { SisigName }));
    }

    // ---------------- Details ----------------

    // Non-positive and unknown ids return 404.
    [TestCase(0)]
    [TestCase(999)]
    public async Task Details_ReturnsNotFound_ForInvalidId(int id)
    {
        Assert.That(await CreateController().Details(id), Is.InstanceOf<NotFoundResult>());
    }

    // An available project listing is returned to the view.
    [Test]
    public async Task Details_ReturnsView_ForAvailableListing()
    {
        var sisig = GetSisig();

        var view = await CreateController().Details(sisig.ListingId) as ViewResult;

        Assert.That(view, Is.Not.Null);
        Assert.That((view!.Model as FoodListing)!.FoodName, Is.EqualTo(SisigName));
    }

    // A sold-out listing is no longer visible.
    [Test]
    public async Task Details_ReturnsNotFound_ForSoldOutListing()
    {
        var pastry = GetPastry();
        pastry.Status = ListingStatus.SoldOut;
        _db.SaveChanges();

        Assert.That(await CreateController().Details(pastry.ListingId), Is.InstanceOf<NotFoundResult>());
    }

    // ---------------- Reserve (GET) ----------------

    // The form is filled from the listing, the buyer and the app's own date list.
    [Test]
    public async Task ReserveGet_ReturnsView_WithFormState()
    {
        var sisig = GetSisig();
        using var controller = CreateController();

        var view = await controller.Reserve(sisig.ListingId, 2) as ViewResult;
        var dates = (List<SelectListItem>)controller.ViewData["AvailablePickupDates"]!;

        Assert.That(view, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(controller.ViewData["QuantityReserved"], Is.EqualTo(2));
            Assert.That(dates, Is.Not.Empty);
            Assert.That(controller.ViewData["SelectedPickupDate"], Is.EqualTo(dates[0].Value));
            Assert.That(controller.ViewData["RecipientName"], Is.EqualTo("Ana Santos"));
            Assert.That(controller.ViewData["RecipientEmail"], Is.EqualTo(ValidEmail));
            Assert.That(controller.ViewData["RecipientPhone"], Is.EqualTo(string.Empty));
            Assert.That(dates.All(d => DateOnly.TryParseExact(d.Value, "yyyy-MM-dd", out _)), Is.True);
        });
    }

    // Quantity below 1 or above the remaining stock is a 400 (sisig has 5 - 2 = 3 left).
    [TestCase(0)]
    [TestCase(4)]
    public async Task ReserveGet_ReturnsBadRequest_ForInvalidQuantity(int quantity)
    {
        var sisig = GetSisig();
        using var controller = CreateController();

        var result = await controller.Reserve(sisig.ListingId, quantity);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.Response.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
    }

    // An unavailable listing is a 404.
    [Test]
    public async Task ReserveGet_ReturnsNotFound_ForUnavailableListing()
    {
        using var controller = CreateController();

        var result = await controller.Reserve(999, 1);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.Response.StatusCode, Is.EqualTo(StatusCodes.Status404NotFound));
    }

    // ---------------- Reserve (POST) ----------------

    // A valid reservation uses the project's prices, phone format and pickup window,
    // then redirects to the receipt.
    [Test]
    public async Task ReservePost_CreatesReservationAndRedirects()
    {
        var sisig = GetSisig();
        var pickupDate = await FirstPickupDateAsync(sisig);
        var day = DateOnly.ParseExact(pickupDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        using var controller = CreateController();
        var result = await controller.Reserve(sisig.ListingId, 1, "Ana Santos", ValidPhone, ValidEmail, pickupDate);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(BrowseFoodController.Receipt)));

        using var verifyDb = CreateDbContext();
        var saved = verifyDb.FoodListings.Single(l => l.ListingId == sisig.ListingId);
        var reservation = verifyDb.Reservations.Single();

        Assert.Multiple(() =>
        {
            Assert.That(saved.QuantityReserved, Is.EqualTo(3));
            Assert.That(reservation.TotalAmount, Is.EqualTo(120m));
            Assert.That(reservation.Status, Is.EqualTo(ReservationStatus.Pending));
            Assert.That(reservation.RecipientPhone, Is.EqualTo(ValidPhone));
            Assert.That(reservation.PickUpFrom, Is.EqualTo(day.ToDateTime(sisig.PickUpFrom)));
            Assert.That(reservation.PickUpBy, Is.EqualTo(day.ToDateTime(sisig.PickUpBy)));
            Assert.That(reservation.PickUpCode, Does.StartWith($"SYG-{day.ToString("MMdd", CultureInfo.InvariantCulture)}-"));
        });
    }

    // Taking the last units flips the listing to SoldOut.
    [Test]
    public async Task ReservePost_MarksListingSoldOut_WhenFullyReserved()
    {
        var pastry = GetPastry();
        var pickupDate = await FirstPickupDateAsync(pastry);

        using (var controller = CreateController())
        {
            await controller.Reserve(pastry.ListingId, pastry.QuantityTotal, "Ana Santos", ValidPhone, ValidEmail, pickupDate);
        }

        using var verifyDb = CreateDbContext();
        Assert.That(verifyDb.FoodListings.Single(l => l.ListingId == pastry.ListingId).Status, Is.EqualTo(ListingStatus.SoldOut));
    }

    // Invalid form values re-render the form with one error per bad field and save nothing.
    [Test]
    public async Task ReservePost_RedisplaysForm_WithValidationErrors()
    {
        var sisig = GetSisig();
        using var controller = CreateController();

        var result = await controller.Reserve(sisig.ListingId, 0, "", "abc", "not-an-email", "not-a-date");

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.Multiple(() =>
        {
            Assert.That(controller.ModelState.Keys, Does.Contain("quantityReserved"));
            Assert.That(controller.ModelState.Keys, Does.Contain("recipientName"));
            Assert.That(controller.ModelState.Keys, Does.Contain("recipientPhone"));
            Assert.That(controller.ModelState.Keys, Does.Contain("recipientEmail"));
            Assert.That(controller.ModelState.Keys, Does.Contain("selectedPickupDate"));
        });

        using var verifyDb = CreateDbContext();
        Assert.That(verifyDb.Reservations.Count(), Is.Zero);
        Assert.That(verifyDb.FoodListings.Single(l => l.ListingId == sisig.ListingId).QuantityReserved, Is.EqualTo(2));
    }

    // A listing that became unavailable is rejected with the 404 error view.
    [Test]
    public async Task ReservePost_ReturnsNotFound_ForUnavailableListing()
    {
        var pastry = GetPastry();
        pastry.Status = ListingStatus.SoldOut;
        _db.SaveChanges();

        using var controller = CreateController();
        var result = await controller.Reserve(pastry.ListingId, 1, "Ana Santos", ValidPhone, ValidEmail, "2000-01-01");

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.Response.StatusCode, Is.EqualTo(StatusCodes.Status404NotFound));
    }

    // All pickup dates vanish while the buyer is still on the form: submitting the
    // date captured earlier must fail, create nothing and leave stock untouched.
    [Test]
    public async Task ReservePost_Fails_WhenAllPickupDatesExpireWhileOnTheCheckoutForm()
    {
        var sisig = GetSisig();
        var pickupDate = await FirstPickupDateAsync(sisig); // form opened successfully

        // Time passes beyond the listing expiry while the buyer is filling the form.
        sisig.ExpiryAt = DateTimeHelper.NowPh.AddMinutes(-1);
        _db.SaveChanges();

        using var controller = CreateController();
        var result = await controller.Reserve(sisig.ListingId, 1, "Ana Santos", ValidPhone, ValidEmail, pickupDate);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.Response.StatusCode, Is.EqualTo(StatusCodes.Status404NotFound));

        using var verifyDb = CreateDbContext();
        Assert.That(verifyDb.Reservations.Count(), Is.Zero);
        Assert.That(verifyDb.FoodListings.Single(l => l.ListingId == sisig.ListingId).QuantityReserved, Is.EqualTo(2));
    }

    // An overnight window (10 PM - 2 AM) stores PickUpBy on the following day.
    [Test]
    public async Task ReservePost_UsesOvernightWindowEndingNextDay()
    {
        var listing = CreateOvernightListing();
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var pickupDate = await FirstPickupDateAsync(listing);
        var day = DateOnly.ParseExact(pickupDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        using (var controller = CreateController())
        {
            await controller.Reserve(listing.ListingId, 1, "Ana Santos", ValidPhone, ValidEmail, pickupDate);
        }

        using var verifyDb = CreateDbContext();
        var reservation = verifyDb.Reservations.Single();
        Assert.Multiple(() =>
        {
            Assert.That(reservation.PickUpFrom, Is.EqualTo(day.ToDateTime(new TimeOnly(22, 0))));
            Assert.That(reservation.PickUpBy, Is.EqualTo(day.AddDays(1).ToDateTime(new TimeOnly(2, 0))));
        });
    }

    // When all 999 codes for the selected date are used, the form shows a slot error.
    [Test]
    public async Task ReservePost_RedisplaysForm_WhenPickupCodesAreExhausted()
    {
        var sisig = GetSisig();
        var pickupDate = await FirstPickupDateAsync(sisig);
        var prefix = $"SYG-{DateOnly.ParseExact(pickupDate, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("MMdd", CultureInfo.InvariantCulture)}-";

        _db.Reservations.AddRange(Enumerable.Range(1, 999)
            .Select(n => CreateReservation(sisig, 1, $"{prefix}{n:D3}")));
        _db.SaveChanges();

        using var controller = CreateController();
        var result = await controller.Reserve(sisig.ListingId, 1, "Ana Santos", ValidPhone, ValidEmail, pickupDate);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.ModelState.Keys, Does.Contain("selectedPickupDate"));

        using var verifyDb = CreateDbContext();
        Assert.That(verifyDb.Reservations.Count(), Is.EqualTo(999));
        Assert.That(verifyDb.FoodListings.Single(l => l.ListingId == sisig.ListingId).QuantityReserved, Is.EqualTo(2));
    }

    // ---------------- Receipt ----------------

    // The buyer can view the receipt for their own reservation.
    [Test]
    public async Task Receipt_ReturnsView_ForOwnReservation()
    {
        var sisig = GetSisig();
        var reservation = CreateReservation(sisig, 1);
        _db.Reservations.Add(reservation);
        _db.SaveChanges();

        var view = await CreateController().Receipt(reservation.ReservationId) as ViewResult;

        Assert.That(view, Is.Not.Null);
        var model = view!.Model as Reservation;
        Assert.That(model, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(model!.FoodListing.FoodName, Is.EqualTo(SisigName));
            Assert.That(model.FoodListing.Store.Name, Is.EqualTo(SisigStore));
        });
    }

    // Another buyer's reservation is not accessible.
    [Test]
    public async Task Receipt_ReturnsNotFound_ForAnotherBuyersReservation()
    {
        _db.Buyers.Add(new Buyer
        {
            BuyerId = 2,
            Name = "Juan Dela Cruz",
            Email = "juan@example.com",
            Password = "DummyPassword123!",
            CreatedAt = DateTimeHelper.NowPh
        });
        var sisig = GetSisig();
        var reservation = CreateReservation(sisig, 2);
        _db.Reservations.Add(reservation);
        _db.SaveChanges();

        using var controller = CreateController();
        var result = await controller.Receipt(reservation.ReservationId);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.Response.StatusCode, Is.EqualTo(StatusCodes.Status404NotFound));
    }

    // Invalid ids return the 404 error view.
    [TestCase(0)]
    [TestCase(999)]
    public async Task Receipt_ReturnsNotFound_ForInvalidId(int id)
    {
        using var controller = CreateController();
        var result = await controller.Receipt(id);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(controller.Response.StatusCode, Is.EqualTo(StatusCodes.Status404NotFound));
    }

    // ---------------- Helpers ----------------

    // Copies the Program.cs sample data: two stores, buyer Ana Santos and two listings.
    private static void SeedProjectData(ApplicationDbContext db)
    {
        var now = DateTimeHelper.NowPh;
        var expiry = now.Date.AddDays(3).AddHours(21);

        db.Stores.AddRange(
            new Store { StoreId = 1, Name = SisigStore, Address = "Manila", Email = "lutongbahay@example.com", Password = "DummyPassword123!", CreatedAt = now },
            new Store { StoreId = 2, Name = PastryStore, Address = "Manila", Email = "dailybread@example.com", Password = "DummyPassword123!", CreatedAt = now });

        db.Buyers.Add(new Buyer
        {
            BuyerId = 1,
            Name = "Ana Santos",
            Email = ValidEmail,
            Password = "DummyPassword123!",
            CreatedAt = now
        });

        db.FoodListings.AddRange(
            new FoodListing
            {
                StoreId = 1,
                FoodName = SisigName,
                Description = "A hearty serving of sizzling sisig with steamed rice and calamansi.",
                QuantityTotal = 5,
                QuantityReserved = 2,
                OriginalPrice = 240m,
                DiscountedPrice = 120m,
                PickUpFrom = new TimeOnly(17, 0),
                PickUpBy = new TimeOnly(19, 0),
                Status = ListingStatus.Available,
                ExpiryAt = expiry,
                CreatedAt = now
            },
            new FoodListing
            {
                StoreId = 2,
                FoodName = PastryName,
                Description = "Assorted croissants, danishes and brioche baked fresh this morning.",
                QuantityTotal = 5,
                QuantityReserved = 0,
                OriginalPrice = 180m,
                DiscountedPrice = 90m,
                PickUpFrom = new TimeOnly(18, 0),
                PickUpBy = new TimeOnly(20, 0),
                Status = ListingStatus.Available,
                ExpiryAt = expiry,
                CreatedAt = now
            });

        db.SaveChanges();
    }

    // A late-night listing used only by the overnight-window test.
    private static FoodListing CreateOvernightListing() => new()
    {
        StoreId = 2,
        FoodName = "Late-night pastry bundle",
        QuantityTotal = 5,
        QuantityReserved = 0,
        OriginalPrice = 180m,
        DiscountedPrice = 90m,
        PickUpFrom = new TimeOnly(22, 0),
        PickUpBy = new TimeOnly(2, 0),
        Status = ListingStatus.Available,
        ExpiryAt = DateTimeHelper.NowPh.Date.AddDays(2).AddHours(23),
        CreatedAt = DateTimeHelper.NowPh
    };

    // Asks the app which pickup date is valid right now instead of hard-coding one.
    private async Task<string> FirstPickupDateAsync(FoodListing listing)
    {
        using var controller = CreateController();
        await controller.Reserve(listing.ListingId, 1);
        return ((List<SelectListItem>)controller.ViewData["AvailablePickupDates"]!)[0].Value;
    }

    private FoodListing GetSisig() => _db.FoodListings.Single(l => l.FoodName == SisigName);

    private FoodListing GetPastry() => _db.FoodListings.Single(l => l.FoodName == PastryName);

    // The controller under test; the claim carries the seeded buyer (Ana Santos, id 1).
    private BrowseFoodController CreateController()
    {
        var controller = new BrowseFoodController(_db);
        controller.ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(1, "Buyer") };
        return controller;
    }

    // A request context carrying the buyer claim, which replaced the hardcoded MockBuyerId.
    private static DefaultHttpContext CreateHttpContext(int buyerId)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, buyerId.ToString()),
            new Claim(ClaimTypes.Role, "Buyer")
        }, "TestAuth"));
        return context;
    }

    // A second context over the same database, for asserting saved state.
    private ApplicationDbContext CreateDbContext() => new(_options);

    private static Reservation CreateReservation(FoodListing listing, int buyerId, string code = "SYG-1212-001") => new()
    {
        ListingId = listing.ListingId,
        BuyerId = buyerId,
        QuantityReserved = 1,
        TotalAmount = listing.DiscountedPrice,
        PickUpCode = code,
        PickUpFrom = DateTimeHelper.NowPh.Date.AddHours(17),
        PickUpBy = DateTimeHelper.NowPh.Date.AddHours(19),
        Status = ReservationStatus.Pending,
        CreatedAt = DateTimeHelper.NowPh,
        RecipientName = "Ana Santos",
        RecipientPhone = ValidPhone,
        RecipientEmail = ValidEmail
    };
}

// Two buyers race for the last unit. This fixture uses SQL Server because the
// controller's Serializable transaction is what prevents double-booking, and
// EF InMemory ignores transactions entirely.
[TestFixture]
public class BrowseFoodConcurrencyTests
{
    private const string SisigName = "Sizzling sisig rice meal";
    private const string ValidPhone = "+639171234567";

    private string _connectionString = null!;

    [SetUp]
    public void SetUp()
    {
        var database = $"SayangRace_{Guid.NewGuid():N}";
        _connectionString = $"Server=(localdb)\\MSSQLLocalDB;Database={database};Trusted_Connection=True;TrustServerCertificate=True";

        using var db = CreateDbContext();
        db.Database.EnsureCreated();

        var now = DateTimeHelper.NowPh;
        var store = new Store { Name = "Lutong Bahay Kitchen", Address = "Manila", Email = "lutongbahay@example.com", Password = "DummyPassword123!", CreatedAt = now };
        db.Stores.Add(store);
        db.Buyers.Add(new Buyer { Name = "Ana Santos", Email = "ana@example.com", Password = "DummyPassword123!", CreatedAt = now });
        db.SaveChanges();

        // Save the store first so its generated key can be used by the listing.
        db.FoodListings.Add(new FoodListing
        {
            StoreId = store.StoreId,
            FoodName = SisigName,
            QuantityTotal = 1,
            QuantityReserved = 0,
            OriginalPrice = 240m,
            DiscountedPrice = 120m,
            PickUpFrom = new TimeOnly(17, 0),
            PickUpBy = new TimeOnly(19, 0),
            Status = ListingStatus.Available,
            ExpiryAt = now.Date.AddDays(3).AddHours(21),
            CreatedAt = now
        });
        db.SaveChanges();
    }

    [TearDown]
    public void TearDown()
    {
        using var db = CreateDbContext();
        db.Database.EnsureDeleted();
    }

    // With one unit left, two simultaneous confirmations must produce exactly one reservation.
    [Test]
    public async Task ReservePost_TwoBuyersConfirmLastUnitAtSameTime_OnlyOneSucceeds()
    {
        int listingId;
        string pickupDate;

        using (var db = CreateDbContext())
        {
            listingId = db.FoodListings.Single(l => l.FoodName == SisigName).ListingId;
        }

        // Discover a valid pickup date through the app itself.
        using (var db = CreateDbContext())
        using (var controller = CreateController(db))
        {
            await controller.Reserve(listingId, 1);
            pickupDate = ((List<SelectListItem>)controller.ViewData["AvailablePickupDates"]!)[0].Value;
        }

        // Both buyers submit at the same time, each with its own connection.
        var outcomes = await Task.WhenAll(
            TryReserveAsync(listingId, pickupDate, "Buyer One"),
            TryReserveAsync(listingId, pickupDate, "Buyer Two"));

        Assert.That(outcomes.Count(won => won), Is.EqualTo(1), "Exactly one buyer must win the last unit.");

        using var verifyDb = CreateDbContext();
        Assert.Multiple(() =>
        {
            Assert.That(verifyDb.Reservations.Count(), Is.EqualTo(1));
            Assert.That(verifyDb.FoodListings.Single().QuantityReserved, Is.EqualTo(1));
            Assert.That(verifyDb.FoodListings.Single().Status, Is.EqualTo(ListingStatus.SoldOut));
        });
    }

    // Returns true when the POST won; a lost race may end as an error view or as a
    // deadlock victim, both of which mean "no reservation was created".
    private async Task<bool> TryReserveAsync(int listingId, string pickupDate, string buyerName)
    {
        try
        {
            using var db = CreateDbContext();
            using var controller = CreateController(db);
            var email = $"{buyerName.Replace(" ", "").ToLowerInvariant()}@example.com";
            var result = await controller.Reserve(listingId, 1, buyerName, ValidPhone, email, pickupDate);
            return result is RedirectToActionResult;
        }
        catch (Exception ex) when (IsRaceLoss(ex))
        {
            // The losing buyer may see a 404-style view or a deadlock victim error.
            return false;
        }
    }

    // True for the exception shapes a losing transaction can produce:
    // a save-time DbUpdateException, a raw SqlException, or EF's transient
    // InvalidOperationException wrapping either of them.
    private static bool IsRaceLoss(Exception ex) =>
        ex is DbUpdateException
        || ex is SqlException
        || (ex is InvalidOperationException && ex.InnerException is DbUpdateException or SqlException);

    private static BrowseFoodController CreateController(ApplicationDbContext db)
    {
        var controller = new BrowseFoodController(db);

        // The fixture's buyer is the first row inserted, so this matches the old MockBuyerId = 1.
        var buyerId = db.Buyers.Select(b => b.BuyerId).First();
        controller.ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(buyerId, "Buyer") };
        return controller;
    }

    private ApplicationDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(_connectionString).Options);
}

// A request context carrying the cookie claims the BrowseFood actions now read instead of MockBuyerId.
internal static class TestAuth
{
    public static DefaultHttpContext CreateHttpContext(int accountId, string role)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
            new Claim(ClaimTypes.Role, role)
        }, "TestAuth"));
        return context;
    }
}
