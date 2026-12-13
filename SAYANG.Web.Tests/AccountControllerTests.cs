using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SAYANG.Web.Controllers;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace SAYANG.Web.Tests;

[TestFixture]
public class AccountControllerTests
{
    private DbContextOptions<ApplicationDbContext> _options = null!;
    private ApplicationDbContext _db = null!;
    private AccountController _controller = null!;
    private FakeAuthenticationService _authentication = null!;
    private ServiceProvider _services = null!;

    [SetUp]
    public void SetUp()
    {
        // A fresh in-memory database per test keeps the unique email rules isolated
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _db = new ApplicationDbContext(_options);

        // The controller calls SignInAsync/SignOutAsync, which resolve IAuthenticationService from RequestServices.
        _authentication = new FakeAuthenticationService();
        _services = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(_authentication)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = _services };

        _controller = new AccountController(_db)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new TestTempDataProvider()),
            Url = new FakeUrlHelper()
        };
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _db.Dispose();
        _services.Dispose();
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
    public void Login_Get_ReturnsViewWithReturnUrl()
    {
        var result = _controller.Login("/BrowseFood");

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ViewData["ReturnUrl"], Is.EqualTo("/BrowseFood"));
    }

    [Test]
    public async Task Login_Post_WithBuyerCredentials_SignsInWithBuyerClaimsAndRedirectsToBrowseFood()
    {
        var buyer = AddBuyer();

        // No view model; the action takes named parameters.
        var result = await _controller.Login(
            email: "ANA@Example.com",
            password: "secret123",
            role: "Buyer",
            rememberMe: false,
            returnUrl: null);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo("Index"));
        Assert.That(redirect.ControllerName, Is.EqualTo("BrowseFood"));

        var principal = _authentication.SignedInPrincipal;
        Assert.That(principal, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(principal!.FindFirst(ClaimTypes.NameIdentifier)!.Value, Is.EqualTo(buyer.BuyerId.ToString()));
            Assert.That(principal.FindFirst(ClaimTypes.Name)!.Value, Is.EqualTo("Ana Santos"));
            Assert.That(principal.FindFirst(ClaimTypes.Role)!.Value, Is.EqualTo("Buyer"));
            Assert.That(_authentication.SignedInProperties!.IsPersistent, Is.False);
        });
    }

    [Test]
    public async Task Login_Post_WithStoreCredentials_SignsInWithStoreClaimsAndRedirectsToFoodListing()
    {
        var store = AddStore();

        var result = await _controller.Login(
            email: "store@example.com",
            password: "secret123",
            role: "Store",
            rememberMe: false,
            returnUrl: null);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo("Index"));
        Assert.That(redirect.ControllerName, Is.EqualTo("FoodListing"));

        var principal = _authentication.SignedInPrincipal;
        Assert.That(principal, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(principal!.FindFirst(ClaimTypes.NameIdentifier)!.Value, Is.EqualTo(store.StoreId.ToString()));
            Assert.That(principal.FindFirst(ClaimTypes.Name)!.Value, Is.EqualTo("Lutong Bahay Kitchen"));
            Assert.That(principal.FindFirst(ClaimTypes.Role)!.Value, Is.EqualTo("Store"));
        });
    }

    [Test]
    public async Task Login_Post_WithRememberMe_IssuesPersistentCookie()
    {
        AddBuyer();

        await _controller.Login(
            email: "ana@example.com",
            password: "secret123",
            role: "Buyer",
            rememberMe: true,
            returnUrl: null);

        Assert.That(_authentication.SignedInProperties!.IsPersistent, Is.True);
    }

    [Test]
    public async Task Login_Post_WithWrongPassword_ReturnsInvalidCredentialsWithoutSigningIn()
    {
        AddBuyer();

        var result = await _controller.Login(
            email: "ana@example.com",
            password: "wrong-password",
            role: "Buyer",
            rememberMe: false,
            returnUrl: null);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(ModelError(), Is.EqualTo("Invalid credentials."));
        Assert.That(_authentication.SignedInPrincipal, Is.Null);
    }

    [Test]
    public async Task Login_Post_WithEmailFromOtherRole_ReturnsSameInvalidCredentials()
    {
        // The address exists as a Buyer; selecting Store must not reveal that.
        AddBuyer();

        var result = await _controller.Login(
            email: "ana@example.com",
            password: "secret123",
            role: "Store",
            rememberMe: false,
            returnUrl: null);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(ModelError(), Is.EqualTo("Invalid credentials."));
        Assert.That(_authentication.SignedInPrincipal, Is.Null);
    }

    [Test]
    public async Task Login_Post_WithUnknownEmail_ReturnsInvalidCredentials()
    {
        var result = await _controller.Login(
            email: "ghost@example.com",
            password: "secret123",
            role: "Buyer",
            rememberMe: false,
            returnUrl: null);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(ModelError(), Is.EqualTo("Invalid credentials."));
        Assert.That(_authentication.SignedInPrincipal, Is.Null);
    }

    [Test]
    public async Task Login_Post_WithUnknownRole_ReturnsViewWithoutSigningIn()
    {
        AddBuyer();

        var result = await _controller.Login(
            email: "ana@example.com",
            password: "secret123",
            role: "Admin",
            rememberMe: false,
            returnUrl: null);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState["Role"]!.Errors, Is.Not.Empty);
        Assert.That(_authentication.SignedInPrincipal, Is.Null);
    }

    [Test]
    public async Task Login_Post_WithLocalReturnUrl_RedirectsToThatPage()
    {
        AddBuyer();

        var result = await _controller.Login(
            email: "ana@example.com",
            password: "secret123",
            role: "Buyer",
            rememberMe: false,
            returnUrl: "/BrowseFood/Details/5");

        var redirect = result as LocalRedirectResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.Url, Is.EqualTo("/BrowseFood/Details/5"));
    }

    [TestCase("https://evil.example")]
    [TestCase("//evil.example")]
    public async Task Login_Post_WithExternalReturnUrl_IgnoresItAndUsesRoleLanding(string returnUrl)
    {
        AddBuyer();

        var result = await _controller.Login(
            email: "ana@example.com",
            password: "secret123",
            role: "Buyer",
            rememberMe: false,
            returnUrl: returnUrl);

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ControllerName, Is.EqualTo("BrowseFood"));
    }

    [Test]
    public async Task Logout_Post_SignsOutAndRedirectsHome()
    {
        var result = await _controller.Logout();

        var redirect = result as RedirectToActionResult;
        Assert.That(redirect, Is.Not.Null);
        Assert.That(redirect!.ActionName, Is.EqualTo("Index"));
        Assert.That(redirect.ControllerName, Is.EqualTo("Home"));
        Assert.That(_authentication.SignedOut, Is.True);
    }

    private Buyer AddBuyer(string email = "ana@example.com", string password = "secret123")
    {
        var buyer = new Buyer { Name = "Ana Santos", Email = email };
        buyer.Password = new PasswordHasher<Buyer>().HashPassword(buyer, password);
        _db.Buyers.Add(buyer);
        _db.SaveChanges();
        return buyer;
    }

    private Store AddStore(string email = "store@example.com", string password = "secret123")
    {
        var store = new Store { Name = "Lutong Bahay Kitchen", Address = "Manila", Email = email };
        store.Password = new PasswordHasher<Store>().HashPassword(store, password);
        _db.Stores.Add(store);
        _db.SaveChanges();
        return store;
    }

    private string? ModelError()
    {
        return _controller.ModelState[string.Empty]?.Errors.FirstOrDefault()?.ErrorMessage;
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

    // Stands in for the cookie handler and records the principal/properties the controller tried to sign in or out.
    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public ClaimsPrincipal? SignedInPrincipal { get; private set; }
        public AuthenticationProperties? SignedInProperties { get; private set; }
        public bool SignedOut { get; private set; }

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignedInPrincipal = principal;
            SignedInProperties = properties;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignedOut = true;
            return Task.CompletedTask;
        }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;
    }

    private sealed class FakeUrlHelper : IUrlHelper
    {
        public ActionContext ActionContext => null!;
        public string? Action(UrlActionContext c) => null;
        public string? Content(string? contentPath) => contentPath;
        public bool IsLocalUrl(string? url) => false;
        public string? Link(string? routeName, object? values) => null;
        public string? RouteUrl(UrlRouteContext c) => null;
    }
}
