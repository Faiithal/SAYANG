using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Diagnostics;

namespace SAYANG.Web.Controllers
{
    public class HomeController : Controller
    {
        // Database context injected via constructor dependency injection
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var nowPh = DateTimeHelper.NowPh;

            // Recent listings that are still available, have stock left, and have not expired
            var recentListings = await _db.FoodListings
                .AsNoTracking()
                .Include(l => l.Store)
                .Where(l => l.Status == ListingStatus.Available
                    && (l.QuantityTotal - l.QuantityReserved) > 0
                    && l.ExpiryAt > nowPh)
                .OrderByDescending(l => l.CreatedAt)
                .ThenByDescending(l => l.ListingId)
                .Take(4)
                .ToListAsync();

            // Map database rows to the display model used by Views/Home/Index.cshtml
            var featuredListings = recentListings.Select(l => new FoodRescueItem
            {
                Id = l.ListingId,
                Title = l.FoodName,
                StoreName = l.Store.Name,
                Price = l.DiscountedPrice,
                OriginalPrice = l.OriginalPrice,
                DiscountPercent = l.OriginalPrice > 0
                    ? (int)Math.Round((l.OriginalPrice - l.DiscountedPrice) / l.OriginalPrice * 100m, MidpointRounding.AwayFromZero)
                    : 0,
                QuantityAvailable = l.QuantityTotal - l.QuantityReserved,
                UnitLabel = "items",
                PickupWindow = $"{l.PickUpFrom:h:mm tt}–{l.PickUpBy:h:mm tt}"
            }).ToList();

            var model = new HomeIndexViewModel
            {
                FeaturedListings = featuredListings,
                Steps = new List<RescueStep>
                {
                    new RescueStep
                    {
                        Number = "01",
                        Title = "Find your favourites",
                        Description = "Browse available food from nearby establishments."
                    },
                    new RescueStep
                    {
                        Number = "02",
                        Title = "Confirm your reservation",
                        Description = "Check the quantity, allergens and pickup schedule."
                    },
                    new RescueStep
                    {
                        Number = "03",
                        Title = "Pick up and pay",
                        Description = "Collect on time and pay directly at the store."
                    }
                }
            };

            return View(model);
            if(User.Identity?.IsAuthenticated == true)
            {
                // Redirect to appropriate dashboard based on user role
                if (User.IsInRole("Buyer"))
                {
                    return RedirectToAction("Dashboard", "Buyer");
                }
                else if (User.IsInRole("Store"))
                {
                    return RedirectToAction("Dashboard", "Store");
                }
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult OurMission()
        {
            return View();
        }

        public IActionResult HelpCentre()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Wrong-role access lands here and looks like a missing page
        public IActionResult CannotBeFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            ViewData["ErrorMessage"] = "This page cannot be found.";
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
