using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using System.Diagnostics;

namespace SAYANG.Web.Controllers
{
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
            IEnumerable<FoodListing> objFoodListings = _db.FoodListings.ToList();
            return View(objFoodListings);
        }

        // GET: FoodListingController
        public IActionResult Details(int id)
        {
            if (id == 0)
            {
                return NotFound();
            }

            var obj = _db.FoodListings.Find(id);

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
            // MOCK DATA: Assume the StoreId is 2 for now, but in a real application, you would get this from the logged-in 
            int storeId = 1; // Replace with actual logic to get the StoreId from the logged-in user

            obj.StoreId = storeId;
            obj.Status = ListingStatus.Available; // Set Status to Available

            if (obj.DiscountedPrice > obj.OriginalPrice)
            {
                ModelState.AddModelError("DiscountedPrice", "Discounted price cannot be higher than original price");
            }

            if(obj.PickUpBy <= obj.PickUpFrom)
            {
                ModelState.AddModelError("PickUpBy", "Pick Up By time must be later than Pick Up From time");
            }

            if (obj.ExpiryAt < DateTime.Now)
            {
                ModelState.AddModelError("ExpiryAt", "Expiry date must be in the future");
            }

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
            if (id == 0)
            {
                return NotFound();
            }

            var obj = _db.FoodListings.Find(id);

            if (obj == null)
            {
                return NotFound();
            }

            return View(obj);
        }

        // POST: FoodListingController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(FoodListing obj)
        {

            var foodListing = _db.FoodListings.Find(obj.ListingId);
            if(foodListing == null)
            {
                return NotFound();
            }

            if (obj.QuantityTotal < obj.QuantityReserved)
            {
                ModelState.AddModelError("QuantityTotal", "Quantity Total must be greater than or equal to Quantity Reserved");
            }
            
            if (obj.DiscountedPrice > obj.OriginalPrice)
            {
                ModelState.AddModelError("DiscountedPrice", "Discounted price cannot be higher than original price");
            }

            if (obj.PickUpBy <= obj.PickUpFrom)
            {
                ModelState.AddModelError("PickUpBy", "Pick Up By time must be later than Pick Up From time");
            }

            if (obj.ExpiryAt < DateTime.Now)
            {
                ModelState.AddModelError("ExpiryAt", "Expiry date must be in the future");
            }

            foodListing.Status = obj.QuantityReserved < obj.QuantityTotal ? ListingStatus.Available : ListingStatus.SoldOut;
            foodListing.FoodName = obj.FoodName;
            foodListing.Description = obj.Description;
            foodListing.QuantityTotal = obj.QuantityTotal;
            foodListing.OriginalPrice = obj.OriginalPrice;
            foodListing.DiscountedPrice = obj.DiscountedPrice;
            foodListing.PickUpBy = obj.PickUpBy;
            foodListing.PickUpFrom = obj.PickUpFrom;
            foodListing.ExpiryAt = obj.ExpiryAt;

            if (ModelState.IsValid)
            {
                _db.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(obj);
        }

        // GET: FoodListingController/Delete/5
        public IActionResult Delete(int id)
        {
            if (id == 0)
            {
                return NotFound();
            }

            var obj = _db.FoodListings.Find(id);
            if (obj == null)
            {
                return NotFound();
            }

            return View(obj);
        }

        // POST: FoodListingController/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeletePOST(int id)
        {
            var obj = _db.FoodListings.Find(id);
            if (obj == null)
            {
                return NotFound();
            }

            _db.FoodListings.Remove(obj);
            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }
    }
}
