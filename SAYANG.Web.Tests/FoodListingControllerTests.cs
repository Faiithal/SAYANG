using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;

namespace SAYANG.Web.Tests;

[TestFixture]
public class FoodListingControllerTests
{
    private DbContextOptions<ApplicationDbContext> _options = null!;
    private ApplicationDbContext _db = null!;
    private FoodListingController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _db = new ApplicationDbContext(_options);
        _db.Stores.Add(CreateStore());
        _db.Buyers.Add(CreateBuyer());
        _db.SaveChanges();

        _controller = new FoodListingController(_db)
        {
            // Create reads the store id from the cookie claim, so the fixture supplies a store principal
            ControllerContext = new ControllerContext { HttpContext = TestAuth.CreateHttpContext(1, "Store") }
        };
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _db.Dispose();
    }

    [Test]
    public void FoodListingController_RequiresStoreRole()
    {
        var authorize = typeof(FoodListingController)
            .GetCustomAttribute<AuthorizeAttribute>(inherit: true);

        Assert.That(authorize?.Roles, Is.EqualTo("Store"));
    }

    [Test]
    public void Index_ReturnsViewWithFoodListings()
    {
        var firstListing = CreateListing();
        firstListing.FoodName = "Fresh Bread";

        var secondListing = CreateListing();
        secondListing.FoodName = "Vegetable Box";

        _db.FoodListings.AddRange(firstListing, secondListing);
        _db.SaveChanges();

        var result = _controller.Index();

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);

        var listings = viewResult!.Model as IEnumerable<FoodListing>;
        Assert.That(listings, Is.Not.Null);
        Assert.That(
            listings!.Select(listing => listing.FoodName),
            Is.EquivalentTo(new[] { "Fresh Bread", "Vegetable Box" }));
    }

    [Test]
    public void Create_Get_ReturnsCreateView()
    {
        var result = _controller.Create();

        Assert.That(result, Is.InstanceOf<ViewResult>());
    }

    [Test]
    public void Create_Post_WithValidData_SavesListingAndRedirects()
    {
        var listing = CreateListing();
        listing.FoodName = "New Listing";

        var result = _controller.Create(listing);

        var redirectResult = result as RedirectToActionResult;
        Assert.That(redirectResult, Is.Not.Null);
        Assert.That(redirectResult!.ActionName, Is.EqualTo(nameof(FoodListingController.Index)));

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.SingleOrDefault();

        Assert.That(savedListing, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(savedListing!.FoodName, Is.EqualTo("New Listing"));
            Assert.That(savedListing.StoreId, Is.EqualTo(1));
            Assert.That(savedListing.Status, Is.EqualTo(ListingStatus.Available));
        });
    }

    [Test]
    public void Create_Post_WithInvalidData_DoesNotSaveListing()
    {
        var listing = CreateListing();
        listing.OriginalPrice = 100m;
        listing.DiscountedPrice = 150m;

        var result = _controller.Create(listing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
    }

    [Test]
    public void Create_Post_WithPostedReservedQuantity_IgnoresPostedValue()
    {
        var listing = CreateListing();
        listing.QuantityReserved = 50;

        var result = _controller.Create(listing);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single();
        Assert.That(savedListing.QuantityReserved, Is.Zero);
    }

    [Test]
    public void Create_Post_WithEqualPrices_DoesNotSaveListing()
    {
        var listing = CreateListing();
        listing.OriginalPrice = 100m;
        listing.DiscountedPrice = 100m;

        var result = _controller.Create(listing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
    }

    [Test]
    public void Create_Post_WithPickupWindowEndingAfterExpiry_DoesNotSaveListing()
    {
        var listing = CreateListing();
        listing.ExpiryAt = DateTimeHelper.NowPh.Date.AddDays(1).AddHours(12);
        listing.PickUpFrom = new TimeOnly(17, 0);
        listing.PickUpBy = new TimeOnly(19, 0);

        var result = _controller.Create(listing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("PickUpBy"));

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
    }

    [Test]
    public void Create_Post_WithPickUpByNotLaterThanPickUpFrom_DoesNotSaveListing()
    {
        var listing = CreateListing();
        listing.PickUpFrom = new TimeOnly(18, 0);
        listing.PickUpBy = new TimeOnly(17, 0);

        var result = _controller.Create(listing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("PickUpBy"));

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
    }

    [Test]
    public void Create_Post_WithExpiryInPast_DoesNotSaveListing()
    {
        var listing = CreateListing();
        listing.ExpiryAt = DateTimeHelper.NowPh.AddHours(-1);

        var result = _controller.Create(listing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("ExpiryAt"));

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
    }

    [Test]
    public void FoodListing_WithoutDescription_FailsModelValidation()
    {
        var listing = CreateListing();
        listing.Description = string.Empty;

        var validationResults = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            listing,
            new ValidationContext(listing),
            validationResults,
            validateAllProperties: true);

        Assert.That(isValid, Is.False);
        Assert.That(
            validationResults.SelectMany(result => result.MemberNames),
            Does.Contain(nameof(FoodListing.Description)));
    }

    [Test]
    public void ReservationToListingForeignKey_CascadesDeletion()
    {
        using var db = CreateDbContext();
        var reservationType = db.Model.FindEntityType(typeof(Reservation));
        Assert.That(reservationType, Is.Not.Null);

        var foodListingForeignKey = reservationType!.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(FoodListing));

        Assert.That(foodListingForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
    }

    [Test]
    public void Edit_Get_WithExistingId_ReturnsViewWithListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var result = _controller.Edit(listing.ListingId);

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);

        var model = viewResult!.Model as FoodListing;
        Assert.That(model, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(model!.ListingId, Is.EqualTo(listing.ListingId));
            Assert.That(model.FoodName, Is.EqualTo("Original Food"));
        });
    }

    [Test]
    public void Edit_Post_WithValidData_UpdatesListingAndRedirects()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Updated Food";
        updatedListing.Description = "Updated description";
        updatedListing.QuantityTotal = 10;
        updatedListing.QuantityReserved = 3;
        updatedListing.OriginalPrice = 120m;
        updatedListing.DiscountedPrice = 60m;
        updatedListing.PickUpFrom = new TimeOnly(10, 0);
        updatedListing.PickUpBy = new TimeOnly(18, 0);
        updatedListing.ExpiryAt = DateTimeHelper.NowPh.Date.AddDays(2).AddHours(23);

        var result = _controller.Edit(updatedListing);

        var redirectResult = result as RedirectToActionResult;
        Assert.That(redirectResult, Is.Not.Null);
        Assert.That(redirectResult!.ActionName, Is.EqualTo(nameof(FoodListingController.Index)));

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);

        Assert.Multiple(() =>
        {
            Assert.That(savedListing.FoodName, Is.EqualTo("Updated Food"));
            Assert.That(savedListing.Description, Is.EqualTo("Updated description"));
            Assert.That(savedListing.QuantityTotal, Is.EqualTo(10));
            Assert.That(savedListing.OriginalPrice, Is.EqualTo(120m));
            Assert.That(savedListing.DiscountedPrice, Is.EqualTo(60m));
            Assert.That(savedListing.PickUpFrom, Is.EqualTo(new TimeOnly(10, 0)));
            Assert.That(savedListing.PickUpBy, Is.EqualTo(new TimeOnly(18, 0)));
            Assert.That(savedListing.Status, Is.EqualTo(ListingStatus.Available));
        });
    }

    [Test]
    public void Edit_Post_WithMissingId_ReturnsNotFoundAndDoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId + 100;
        updatedListing.FoodName = "Should Not Persist";

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
    }

    [Test]
    public void Edit_Post_WithInvalidData_DoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Should Not Persist";
        updatedListing.OriginalPrice = 50m;
        updatedListing.DiscountedPrice = 75m;

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
    }

    [Test]
    public void Edit_Post_WithEqualPrices_DoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Should Not Persist";
        updatedListing.OriginalPrice = 100m;
        updatedListing.DiscountedPrice = 100m;

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
        Assert.That(savedListing.DiscountedPrice, Is.EqualTo(50m));
    }

    [Test]
    public void Edit_Post_WithPickupWindowEndingAfterExpiry_DoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Should Not Persist";
        updatedListing.ExpiryAt = DateTimeHelper.NowPh.Date.AddDays(1).AddHours(12);
        updatedListing.PickUpFrom = new TimeOnly(17, 0);
        updatedListing.PickUpBy = new TimeOnly(19, 0);

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("PickUpBy"));

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
    }

    [Test]
    public void Edit_Post_WithPickUpByNotLaterThanPickUpFrom_DoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Should Not Persist";
        updatedListing.PickUpFrom = new TimeOnly(18, 0);
        updatedListing.PickUpBy = new TimeOnly(17, 0);

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("PickUpBy"));

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
    }

    [Test]
    public void Edit_Post_WithExpiryInPast_DoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Should Not Persist";
        updatedListing.ExpiryAt = DateTimeHelper.NowPh.AddHours(-1);

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("ExpiryAt"));

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
    }

    [Test]
    public void Edit_Post_WithQuantityTotalBelowReserved_DoesNotUpdateListing()
    {
        var listing = CreateListing();
        listing.QuantityReserved = 5;
        listing.FoodName = "Original Food";
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.FoodName = "Should Not Persist";
        updatedListing.QuantityTotal = 4;

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
        Assert.That(_controller.ModelState.Keys, Does.Contain("QuantityTotal"));

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.FoodName, Is.EqualTo("Original Food"));
        Assert.That(savedListing.QuantityTotal, Is.EqualTo(10));
        Assert.That(savedListing.QuantityReserved, Is.EqualTo(5));
    }

    [Test]
    public void Edit_Post_WithTamperedQuantityReserved_KeepsPersistedReservedAndStatus()
    {
        var listing = CreateListing();
        listing.QuantityReserved = 3;
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.QuantityReserved = 99;
        updatedListing.QuantityTotal = 10;

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.QuantityReserved, Is.EqualTo(3));
        Assert.That(savedListing.Status, Is.EqualTo(ListingStatus.Available));
    }

    [Test]
    public void Edit_Post_OnSoldOutListing_KeepsStatusSoldOut()
    {
        var listing = CreateListing();
        listing.QuantityReserved = 10;
        listing.Status = ListingStatus.SoldOut;
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var updatedListing = CreateListing();
        updatedListing.ListingId = listing.ListingId;
        updatedListing.QuantityReserved = 0;
        updatedListing.QuantityTotal = 10;

        var result = _controller.Edit(updatedListing);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

        using var verificationDb = CreateDbContext();
        var savedListing = verificationDb.FoodListings.Single(item => item.ListingId == listing.ListingId);
        Assert.That(savedListing.QuantityReserved, Is.EqualTo(10));
        Assert.That(savedListing.Status, Is.EqualTo(ListingStatus.SoldOut));
    }

    [Test]
    public async Task Delete_Post_WithValidId_DeletesListingAndRedirects()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var result = _controller.DeletePOST(listing.ListingId);

        var redirectResult = await result as RedirectToActionResult;
        Assert.That(redirectResult, Is.Not.Null);
        Assert.That(redirectResult!.ActionName, Is.EqualTo(nameof(FoodListingController.Index)));

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
    }

    [Test]
    public async Task Delete_Post_WithInvalidId_ReturnsNotFoundAndDoesNotDeleteListing()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        _db.SaveChanges();

        var result = await _controller.DeletePOST(listing.ListingId + 100);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Delete_Post_WithPendingReservation_ReturnsErrorAndDoesNotDeleteListing()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        await _db.SaveChangesAsync();

        var reservation = CreateReservation();
        reservation.ListingId = listing.ListingId;
        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        var result = await _controller.DeletePOST(listing.ListingId);

        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Delete_Post_WithPickedUpReservation_DeletesListingAndReservation()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        await _db.SaveChangesAsync();

        var reservation = CreateReservation();
        reservation.ListingId = listing.ListingId;
        reservation.Status = ReservationStatus.PickedUp;
        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        var result = await _controller.DeletePOST(listing.ListingId);
        var redirectResult = result as RedirectToActionResult;

        Assert.That(redirectResult, Is.Not.Null);
        Assert.That(redirectResult!.ActionName, Is.EqualTo(nameof(FoodListingController.Index)));

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
        Assert.That(verificationDb.Reservations.Count(), Is.Zero);
    }

    [Test]
    public async Task Delete_Post_WithCancelledReservation_DeletesListingAndReservation()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        await _db.SaveChangesAsync();

        var reservation = CreateReservation();
        reservation.ListingId = listing.ListingId;
        reservation.Status = ReservationStatus.Cancelled;
        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        var result = await _controller.DeletePOST(listing.ListingId);
        var redirectResult = result as RedirectToActionResult;

        Assert.That(redirectResult, Is.Not.Null);
        Assert.That(redirectResult!.ActionName, Is.EqualTo(nameof(FoodListingController.Index)));

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.Zero);
        Assert.That(verificationDb.Reservations.Count(), Is.Zero);
    }

    [Test]
    public async Task Delete_Post_WithPendingAndResolvedReservations_ReturnsErrorAndKeepsListing()
    {
        var listing = CreateListing();
        _db.FoodListings.Add(listing);
        await _db.SaveChangesAsync();

        var cancelled = CreateReservation();
        cancelled.ListingId = listing.ListingId;
        cancelled.Status = ReservationStatus.Cancelled;
        _db.Reservations.Add(cancelled);

        var pending = CreateReservation();
        pending.ReservationId = 2;
        pending.ListingId = listing.ListingId;
        pending.Status = ReservationStatus.Pending;
        _db.Reservations.Add(pending);
        await _db.SaveChangesAsync();

        var result = await _controller.DeletePOST(listing.ListingId);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.FoodListings.Count(), Is.EqualTo(1));
        Assert.That(verificationDb.Reservations.Count(), Is.EqualTo(2));
    }

    private ApplicationDbContext CreateDbContext()
    {
        return new ApplicationDbContext(_options);
    }

    private static Store CreateStore()
    {
        return new Store
        {
            StoreId = 1,
            Name = "Test Store",
            Address = "123 Test Street",
            Email = "store@example.com",
            Password = "hashed-password"
        };
    }

    private static Buyer CreateBuyer()
    {
        return new Buyer
        {
            BuyerId = 1,
            Name = "Test Buyer",
            Email = "buyer@example.com",
            Password = "hashed-password",
            CreatedAt = DateTimeHelper.NowPh
        };
    }

    private static Reservation CreateReservation()
    {
        return new Reservation
        {
            ReservationId = 1,
            ListingId = 1,
            BuyerId = 1,
            QuantityReserved = 2,
            TotalAmount = 100,
            PickUpCode = "ABC123",
            PickUpFrom = DateTimeHelper.NowPh.AddHours(1),
            PickUpBy = DateTimeHelper.NowPh.AddHours(2),
            Status = ReservationStatus.Pending,
            CreatedAt = DateTimeHelper.NowPh,
            RecipientName = "John Doe",
            RecipientPhone = "1234567890",
            RecipientEmail = "john.doe@example.com",
        };
    }

    private static FoodListing CreateListing()
    {
        return new FoodListing
        {
            StoreId = 1,
            FoodName = "Test Food",
            Description = "Test description",
            QuantityTotal = 10,
            QuantityReserved = 0,
            OriginalPrice = 100m,
            DiscountedPrice = 50m,
            PickUpFrom = new TimeOnly(9, 0),
            PickUpBy = new TimeOnly(17, 0),
            ExpiryAt = DateTimeHelper.NowPh.Date.AddDays(2).AddHours(23),
            CreatedAt = DateTimeHelper.NowPh,
            Status = ListingStatus.Available
        };
    }
}
