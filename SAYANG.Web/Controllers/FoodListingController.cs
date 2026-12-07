using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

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
