using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace SAYANG.Web.Controllers
{
    public class AccountController : Controller
    {
        // Role names shared by the login form, cookie claims and future role checks.
        private const string BuyerRole = "Buyer";
        private const string StoreRole = "Store";

        // Database access for the Buyers and Stores tables
        private readonly ApplicationDbContext _db;

        // PBKDF2 hashers from the shared framework; one per entity type because the generic is part of the API
        private readonly IPasswordHasher<Buyer> _buyerHasher = new PasswordHasher<Buyer>();
        private readonly IPasswordHasher<Store> _storeHasher = new PasswordHasher<Store>();

        public AccountController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Account/ChooseRole
        // Public role picker; the guest decides which sign-up form to open before any account exists.
        [HttpGet]
        public IActionResult ChooseRole()
        {
            return View();
        }

        // GET: /Account/RegisterBuyer
        // Renders the buyer form with an empty entity so tag helpers produce blank inputs.
        [HttpGet]
        public IActionResult RegisterBuyer()
        {
            return View(new Buyer());
        }

        // POST: /Account/RegisterBuyer
        // [Bind] whitelists the form fields, so BuyerId, CreatedAt and Reservations can never be posted.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterBuyer([Bind("Name,Email,Password,ConfirmPassword")] Buyer model)
        {
            // Trim and lowercase the address 
            model.Email = NormalizeEmail(model.Email);

            // Annotations on Buyer cover required fields, email format, 8+ characters and confirmation
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Unique per role table (BR-13): only Buyers is checked, Stores may reuse the address
            var emailTaken = await _db.Buyers.AnyAsync(b => b.Email == model.Email);
            if (emailTaken)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }

            // Trim the display name and replace the raw password with its hash before the entity is tracked
            model.Name = model.Name.Trim();
            model.Password = _buyerHasher.HashPassword(model, model.Password);

            // Persist the new account; BuyerId comes from the identity column and CreatedAt from its initializer
            _db.Buyers.Add(model);
            await _db.SaveChangesAsync();

            // Post/Redirect/Get: a successful POST never renders a view, it hands off to login with a message
            TempData["Success"] = "Your buyer account is ready. Log in to start rescuing food.";
            return RedirectToAction(nameof(Login));
        }

        // GET: /Account/RegisterStore
        // Renders the store form with an empty entity.
        [HttpGet]
        public IActionResult RegisterStore()
        {
            return View(new Store());
        }

        // POST: /Account/RegisterStore
        // [Bind] whitelists the form fields, so StoreId, CreatedAt and FoodListings can never be posted.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterStore([Bind("Name,Address,Email,Password,ConfirmPassword")] Store model)
        {
            // Same canonical email form as the buyer flow
            model.Email = NormalizeEmail(model.Email);

            // Annotations on Store cover required name and address, email format, password length and confirmation
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Unique per role table: only Stores is checked here
            var emailTaken = await _db.Stores.AnyAsync(s => s.Email == model.Email);
            if (emailTaken)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }

            // Trim the display fields and hash the password before the entity is tracked
            model.Name = model.Name.Trim();
            model.Address = model.Address.Trim();
            model.Password = _storeHasher.HashPassword(model, model.Password);

            // Persist the new account; StoreId comes from the identity column and CreatedAt from its initializer
            _db.Stores.Add(model);
            await _db.SaveChangesAsync();

            // Hand off to login with a success message
            TempData["Success"] = "Your store account is ready. Log in to post your first listing.";
            return RedirectToAction(nameof(Login));
        }

        // GET: /Account/Login
        // Accepts the returnUrl carried by the [Authorize] challenge.
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // The view reads these values, so the form can be repopulated after a failed POST.
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        // The role comes from whichever submit button was pressed (Buyer or Store).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string? email,
            string? password,
            string? role,
            bool rememberMe,
            string? returnUrl)
        {
            // Keep what the user typed so a failed attempt does not clear the form
            ViewData["Email"] = email;
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["RememberMe"] = rememberMe;

            // Minimal server-side checks; the credential lookup is the real validation
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("Email", "Email address is required.");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Password", "Password is required.");
            }

            if (role != BuyerRole && role != StoreRole)
            {
                ModelState.AddModelError("Role", "Choose Buyer or Store.");
            }

            if (!ModelState.IsValid)
            {
                return View();
            }

            var normalizedEmail = NormalizeEmail(email);

            if (role == BuyerRole)
            {
                // Credentials are only checked against the selected role table
                var buyer = await _db.Buyers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.Email == normalizedEmail);

                if (buyer is not null && PasswordMatches(_buyerHasher, buyer, buyer.Password, password!))
                {
                    return await SignInAndRedirectAsync(BuyerRole, buyer.BuyerId, buyer.Name, rememberMe, returnUrl);
                }
            }
            else if (role == StoreRole)
            {
                var store = await _db.Stores
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Email == normalizedEmail);

                if (store is not null && PasswordMatches(_storeHasher, store, store.Password, password!))
                {
                    return await SignInAndRedirectAsync(StoreRole, store.StoreId, store.Name, rememberMe, returnUrl);
                }
            }

            // One generic message for every failure, so the form never reveals whether the email exists or under which role.
            ModelState.AddModelError(string.Empty, "Invalid credentials.");
            return View();
            
        }

        // POST: /Account/Logout
        // POST-only logout. POST + antiforgery keeps a link or image from ending the session (FR-A5).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // Issues the cookie with the three claims from the TDD, then redirects to the intended or role landing page.
        private async Task<IActionResult> SignInAndRedirectAsync(
            string role,
            int id,
            string name,
            bool rememberMe,
            string? returnUrl)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, id.ToString()),
                new(ClaimTypes.Name, name),
                new(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, "SayangCookie");

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = rememberMe });

            // Only local paths are honoured, which blocks open redirects such as //evil.example
            if (IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl!);
            }

            return role == BuyerRole
                ? RedirectToAction("Index", "BrowseFood")
                : RedirectToAction("Index", "FoodListing");
        }

        // Treats "success" and "success, rehash needed" the same; only a failed verification is rejected.
        private static bool PasswordMatches<T>(IPasswordHasher<T> hasher, T account, string hash, string provided)
            where T : class
        {
            return hasher.VerifyHashedPassword(account, hash, provided) != PasswordVerificationResult.Failed;
        }

        // Accepts "/path" only; "//host" and "/\host" are protocol-relative and rejected.
        private static bool IsLocalUrl(string? url)
        {
            return !string.IsNullOrEmpty(url)
                && url[0] == '/'
                && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
        }

        // Single canonical email form used by both sign-up flows and, later, by login
        private static string NormalizeEmail(string? email)
        {
            return (email ?? string.Empty).Trim().ToLowerInvariant();
        }
    }
}
