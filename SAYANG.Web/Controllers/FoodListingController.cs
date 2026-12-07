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
            int storeId = 2; // Replace with actual logic to get the StoreId from the logged-in user

            obj.StoreId = storeId;
            obj.QuantityAvailable = obj.QuantityTotal; // Set QuantityAvailable to QuantityTotal
            obj.Status = ListingStatus.Available; // Set Status to Available

            if (obj.DiscountedPrice > obj.OriginalPrice)
            {
                ModelState.AddModelError("DiscountedPrice", "Discounted price cannot be higher than original price");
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

            Debug.WriteLine(string.Join(Environment.NewLine, ModelState
        .Where(x => x.Value?.Errors.Count > 0)
    .SelectMany(x => x.Value!.Errors.Select(e =>
        $"{x.Key}: {(string.IsNullOrEmpty(e.ErrorMessage) ? e.Exception?.Message : e.ErrorMessage)}"))));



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
            if (ModelState.IsValid)
            {
                _db.FoodListings.Update(obj);
                _db.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(obj);
        }

        // GET: FoodListingController/Delete/5
        public ActionResult Delete(int id)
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
        public ActionResult DeletePOST(int id)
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
