using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

namespace SAYANG.Web.Controllers
{
    public class AccountController : Controller
    {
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
        // Stub destination for registration: shows the success message, no credential check yet (FR-A4).
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        // POST: /Account/Login
        // Stopper for the stub form so the design's buttons do not 404/405; real sign-in lands with FR-A4.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string? email, string? password)
        {
            ModelState.AddModelError(string.Empty, "Sign-in is not available in this build yet. Your account is saved, so you can log in once authentication ships.");
            return View();
        }

        // Single canonical email form used by both sign-up flows and, later, by login
        private static string NormalizeEmail(string? email)
        {
            return (email ?? string.Empty).Trim().ToLowerInvariant();
        }
    }
}
