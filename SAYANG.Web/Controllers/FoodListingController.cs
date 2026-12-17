using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Security.Claims;

namespace SAYANG.Web.Controllers
{
    // Login required (role gating deferred)
    [Authorize(Roles = "Store")]
    public class FoodListingController : Controller
    {
        private readonly ApplicationDbContext _db;

        public FoodListingController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: FoodListingController
        public IActionResult Index()
        {
            // GET current logged in store account
            int id = 1;

            if (id == 0)
            {
                return NotFound();
            }

            var store = _db.Stores.Find(id);
            ViewData["StoreName"] = store?.Name ?? "Unknown Store";
            ViewData["StoreAddress"] = store?.Address ?? string.Empty;

            IEnumerable<FoodListing> objFoodListings = _db.FoodListings
                .Include(f => f.Reservations)
                .Where(f => f.StoreId == id)
                .OrderBy(f => f.ExpiryAt)
                .ToList();
            return View(objFoodListings);
        }

        // GET: FoodListingController
        public IActionResult Details(int id)
        {
            // TODO: Validate that the logged-in store account is the owner of the listing before showing details

            if (id == 0)
            {
                return NotFound();
            }

            var obj = _db.FoodListings
                .Include(f => f.Store)
                .Include(f => f.Reservations)
                .FirstOrDefault(f => f.ListingId == id);

            if (obj == null)
            {
                return NotFound();
            }

            return View(obj);
        }

        // GET: FoodListingController/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: FoodListingController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(FoodListing obj)
        {
            // The store id comes from the signed-in store's claim, never the form or a constant
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var storeId))
            {
                return Forbid();
            }

            obj.StoreId = storeId;
            obj.Status = ListingStatus.Available; // Set Status to Available

            if (obj.DiscountedPrice >= obj.OriginalPrice)
            {
                ModelState.AddModelError("DiscountedPrice", "Discounted price must be lower than original price");
            }

            if (obj.PickUpBy <= obj.PickUpFrom)
            {
                ModelState.AddModelError("PickUpBy", "\"Pick Up By\" time must be later than \"Pick Up From\" time");
            }

            if (obj.ExpiryAt < DateTimeHelper.NowPh)
            {
                ModelState.AddModelError("ExpiryAt", "Expiry date must be in the future");
            }

            if (DoesPickupWindowEndAfterExpiry(obj.ExpiryAt, obj.PickUpBy))
            {
                ModelState.AddModelError("PickUpBy", "\"Pick Up By\" time must end before the listing expires");
            }

            obj.QuantityReserved = 0; // Initialize QuantityReserved to 0

            if (ModelState.IsValid)
            {
                _db.FoodListings.Add(obj);
                _db.SaveChanges();
                return RedirectToAction(nameof(Index));
            }

            return View(obj);
        }

        // GET: FoodListingController/Edit/5
        public IActionResult Edit(int id)
        {
            // TODO: Validate that the logged-in store account is the owner of the listing before editing details

            if (id == 0)
            {
                return NotFound();
            }

            var obj = _db.FoodListings.Find(id);

            if (obj == null)
            {
                return NotFound();
            }


            // TODO: Add a default forbidden fallback
            if(obj.StoreId != 1) // Replace with actual logic to get the StoreId from the logged-in user
            {
                return Forbid(); // Return 403 Forbidden if the logged-in store is not the owner of the listing
            }

            return View(obj);
        }

        // POST: FoodListingController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(FoodListing obj)
        {

            var foodListing = _db.FoodListings.Find(obj.ListingId);
            if (foodListing == null)
            {
                return NotFound();
            }

            if (obj.QuantityTotal < foodListing.QuantityReserved)
            {
                ModelState.AddModelError("QuantityTotal", "Quantity Total must be greater than or equal to Quantity Reserved");
            }

            if (obj.DiscountedPrice >= obj.OriginalPrice)
            {
                ModelState.AddModelError("DiscountedPrice", "Discounted price must be lower than original price");
            }

            if (obj.PickUpBy <= obj.PickUpFrom)
            {
                ModelState.AddModelError("PickUpBy", "\"Pick Up By\" time must be later than \"Pick Up From\" time");
            }

            if (obj.ExpiryAt < DateTimeHelper.NowPh)
            {
                ModelState.AddModelError("ExpiryAt", "Expiry date must be in the future");
            }

            if (DoesPickupWindowEndAfterExpiry(obj.ExpiryAt, obj.PickUpBy))
            {
                ModelState.AddModelError("PickUpBy", "\"Pick Up By\" time must end before the listing expires");
            }

            if (ModelState.IsValid)
            {
                foodListing.FoodName = obj.FoodName;
                foodListing.Description = obj.Description;
                foodListing.QuantityTotal = obj.QuantityTotal;
                foodListing.OriginalPrice = obj.OriginalPrice;
                foodListing.DiscountedPrice = obj.DiscountedPrice;
                foodListing.PickUpBy = obj.PickUpBy;
                foodListing.PickUpFrom = obj.PickUpFrom;
                foodListing.ExpiryAt = obj.ExpiryAt;
                foodListing.Status = foodListing.QuantityReserved >= foodListing.QuantityTotal
                    ? ListingStatus.SoldOut
                    : ListingStatus.Available;

                _db.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(obj);
        }

        // POST: FoodListingController/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePOST(int id)
        {
            var obj = await _db.FoodListings.Include(foodListing => foodListing.Reservations).FirstOrDefaultAsync(fl => fl.ListingId == id);
            if (obj == null)
            {
                return NotFound();
            }

            if (obj.Reservations.Any(r => r.Status == ReservationStatus.Pending))
            {
                ModelState.AddModelError(string.Empty, $"The listing \"{obj.FoodName}\" has pending reservations. Cancel them before deleting the listing.");

                var store = _db.Stores.Find(obj.StoreId);
                ViewData["StoreName"] = store?.Name ?? "Unknown Store";
                ViewData["StoreAddress"] = store?.Address ?? string.Empty;

                IEnumerable<FoodListing> objFoodListings = _db.FoodListings
                    .Include(f => f.Reservations)
                    .Where(f => f.StoreId == obj.StoreId)
                    .OrderBy(f => f.ExpiryAt)
                    .ToList();

                return View("Index", objFoodListings);
            }

            _db.FoodListings.Remove(obj);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private static bool DoesPickupWindowEndAfterExpiry(DateTime expiryAt, TimeOnly pickUpBy)
        {
            var pickupEndOnExpiryDate = new DateTime(DateOnly.FromDateTime(expiryAt), pickUpBy);
            return pickupEndOnExpiryDate > expiryAt;
        }
    }
}
