using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

namespace SAYANG.Web.Tests;

[TestFixture]
public class AccountControllerTests
{
    private DbContextOptions<ApplicationDbContext> _options = null!;
    private ApplicationDbContext _db = null!;
    private AccountController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        // A fresh in-memory database per test keeps the unique email rules isolated
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _db = new ApplicationDbContext(_options);

        // The successful POST writes to TempData, so it needs a provider outside a real request
        _controller = new AccountController(_db)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new TestTempDataProvider())
        };
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _db.Dispose();
    }

    [Test]
    public void ChooseRole_Get_ReturnsRoleSelectionView()
    {
        var result = _controller.ChooseRole();

        Assert.That(result, Is.InstanceOf<ViewResult>());
    }

    [Test]
    public void RegisterBuyer_Get_ReturnsViewWithEmptyBuyer()
    {
        var result = _controller.RegisterBuyer();

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);
        Assert.That(viewResult!.Model, Is.InstanceOf<Buyer>());
    }

    [Test]
    public async Task RegisterBuyer_Post_WithValidData_SavesHashedPasswordAndRedirectsToLogin()
    {
        // Padded name and mixed-case email prove normalisation happens before saving
        var model = new Buyer
        {
            Name = "  Ana Santos  ",
            Email = "Ana.Santos@Example.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterBuyer(model);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(AccountController.Login)));

        using var verificationDb = CreateDbContext();
        var savedBuyer = verificationDb.Buyers.Single();

        Assert.Multiple(() =>
        {
            Assert.That(savedBuyer.Name, Is.EqualTo("Ana Santos"));
            Assert.That(savedBuyer.Email, Is.EqualTo("ana.santos@example.com"));
            Assert.That(savedBuyer.Password, Is.Not.EqualTo("secret123"));
            Assert.That(
                new PasswordHasher<Buyer>().VerifyHashedPassword(savedBuyer, savedBuyer.Password, "secret123"),
                Is.Not.EqualTo(PasswordVerificationResult.Failed));
        });
    }

    [Test]
    public async Task RegisterBuyer_Post_WithDuplicateEmail_ReturnsViewWithoutSaving()
    {
        _db.Buyers.Add(new Buyer { Name = "Existing Buyer", Email = "ana@example.com", Password = "hashed-password" });
        await _db.SaveChangesAsync();

        // Mixed-case duplicate must be caught, because the stored address is lowercased
        var model = new Buyer
        {
            Name = "Ana Santos",
            Email = "ANA@example.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterBuyer(model);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState[nameof(Buyer.Email)]!.Errors, Is.Not.Empty);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.Buyers.Count(), Is.EqualTo(1));
    }
    [Test]
    public async Task RegisterBuyer_Post_WithInvalidModelState_ReturnsViewWithoutSaving()
    {
        // Annotations only run during model binding, so the pipeline's failure is simulated here
        _controller.ModelState.AddModelError(nameof(Buyer.Email), "The Email field is not a valid e-mail address.");

        var model = new Buyer
        {
            Name = "Ana Santos",
            Email = "not-an-email",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterBuyer(model);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.Buyers.Count(), Is.Zero);
    }

    [Test]
    public void Buyer_Annotations_FlagMissingNameBadEmailShortPasswordAndMismatch()
    {
        var model = new Buyer
        {
            Name = string.Empty,
            Email = "not-an-email",
            Password = "short",
            ConfirmPassword = "different"
        };

        var errors = Validate(model);

        Assert.Multiple(() =>
        {
            Assert.That(HasErrorFor(errors, nameof(Buyer.Name)), Is.True);
            Assert.That(HasErrorFor(errors, nameof(Buyer.Email)), Is.True);
            Assert.That(HasErrorFor(errors, nameof(Buyer.Password)), Is.True);
            Assert.That(HasErrorFor(errors, nameof(Buyer.ConfirmPassword)), Is.True);
        });
    }

    [Test]
    public void RegisterStore_Get_ReturnsViewWithEmptyStore()
    {
        var result = _controller.RegisterStore();

        var viewResult = result as ViewResult;
        Assert.That(viewResult, Is.Not.Null);
        Assert.That(viewResult!.Model, Is.InstanceOf<Store>());
    }

    [Test]
    public async Task RegisterStore_Post_WithValidData_SavesHashedPasswordAndRedirectsToLogin()
    {
        var model = new Store
        {
            Name = "  Lutong Bahay Kitchen ",
            Address = "  12 Katipunan Ave, Quezon City ",
            Email = "Store@Example.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterStore(model);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo(nameof(AccountController.Login)));

        using var verificationDb = CreateDbContext();
        var savedStore = verificationDb.Stores.Single();

        Assert.Multiple(() =>
        {
            Assert.That(savedStore.Name, Is.EqualTo("Lutong Bahay Kitchen"));
            Assert.That(savedStore.Address, Is.EqualTo("12 Katipunan Ave, Quezon City"));
            Assert.That(savedStore.Email, Is.EqualTo("store@example.com"));
            Assert.That(savedStore.Password, Is.Not.EqualTo("secret123"));
            Assert.That(
                new PasswordHasher<Store>().VerifyHashedPassword(savedStore, savedStore.Password, "secret123"),
                Is.Not.EqualTo(PasswordVerificationResult.Failed));
        });
    }

    [Test]
    public async Task RegisterStore_Post_WithDuplicateEmail_ReturnsViewWithoutSaving()
    {
        _db.Stores.Add(new Store { Name = "Existing Store", Address = "1 Existing Street", Email = "store@example.com", Password = "hashed-password" });
        await _db.SaveChangesAsync();

        var model = new Store
        {
            Name = "Second Branch",
            Address = "45 Aurora Blvd, Manila",
            Email = "store@example.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterStore(model);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState[nameof(Store.Email)]!.Errors, Is.Not.Empty);

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.Stores.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task RegisterStore_Post_WithInvalidModelState_ReturnsViewWithoutSaving()
    {
        _controller.ModelState.AddModelError(nameof(Store.Address), "The Address field is required.");

        var model = new Store
        {
            Name = "Lutong Bahay Kitchen",
            Address = string.Empty,
            Email = "store@example.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterStore(model);

        Assert.That(result, Is.InstanceOf<ViewResult>());

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.Stores.Count(), Is.Zero);
    }

    [Test]
    public void Store_Annotations_RequireNameAddressEmailAndLongPassword()
    {
        var model = new Store
        {
            Name = string.Empty,
            Address = string.Empty,
            Email = "store-at-example",
            Password = "short",
            ConfirmPassword = "short"
        };

        var errors = Validate(model);

        Assert.Multiple(() =>
        {
            Assert.That(HasErrorFor(errors, nameof(Store.Name)), Is.True);
            Assert.That(HasErrorFor(errors, nameof(Store.Address)), Is.True);
            Assert.That(HasErrorFor(errors, nameof(Store.Email)), Is.True);
            Assert.That(HasErrorFor(errors, nameof(Store.Password)), Is.True);
        });
    }

    [Test]
    public async Task RegisterStore_Post_WithEmailAlreadyUsedByBuyer_SavesStoreAccount()
    {
        // BR-13: uniqueness is per role table, so a buyer can also own a store with the same address
        _db.Buyers.Add(new Buyer { Name = "Shared Buyer", Email = "shared@example.com", Password = "hashed-password" });
        await _db.SaveChangesAsync();

        var model = new Store
        {
            Name = "Shared Address Store",
            Address = "8 Shaw Blvd, Mandaluyong",
            Email = "shared@example.com",
            Password = "secret123",
            ConfirmPassword = "secret123"
        };

        var result = await _controller.RegisterStore(model);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

        using var verificationDb = CreateDbContext();
        Assert.That(verificationDb.Stores.Count(), Is.EqualTo(1));
    }

    [Test]
    public void Login_Get_ReturnsView()
    {
        var result = _controller.Login();

        Assert.That(result, Is.InstanceOf<ViewResult>());
    }

    [Test]
    public void Login_Post_ReturnsViewWithNotAvailableMessage()
    {
        var result = _controller.Login("ana@example.com", "secret123");

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState[string.Empty]!.Errors, Is.Not.Empty);
    }

    // Runs the entity's data annotations the way model binding would
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    // True when at least one validation result points at the given property
    private static bool HasErrorFor(IEnumerable<ValidationResult> errors, string member)
    {
        return errors.Any(result => result.MemberNames.Contains(member));
    }

    // Second context over the same in-memory store, used to verify what was actually persisted
    private ApplicationDbContext CreateDbContext()
    {
        return new ApplicationDbContext(_options);
    }

    // In-memory TempData store so the controller can write a success message without a request pipeline
    private sealed class TestTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> _values = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context)
        {
            return _values;
        }

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
            _values = values;
        }
    }
}
