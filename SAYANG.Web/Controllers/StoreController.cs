using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

namespace SAYANG.Web.Controllers
{
    // Store-only management of the reservations placed against this store's listings.
    [Authorize(Roles = "Store")]
    public class StoreController : Controller
    {
        // Database context injected via constructor dependency injection
        private readonly ApplicationDbContext _db;

        public StoreController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Store/Dashboard
        // Landing page for the signed-in store: today's stats, active listings and recent reservations.
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            // The store id comes from the cookie claim, never from the URL
            if (!TryGetStoreId(out var storeId))
            {
                return Forbid();
            }

            var store = await _db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.StoreId == storeId);
            if (store == null)
            {
                return Forbid();
            }

            var nowPh = DateTimeHelper.NowPh;

            // Active listings: available, not expired, stock left — also drives the table and meal count
            var activeListings = await _db.FoodListings
                .AsNoTracking()
                .Where(l => l.StoreId == storeId
                    && l.Status == ListingStatus.Available
                    && l.ExpiryAt > nowPh
                    && (l.QuantityTotal - l.QuantityReserved) > 0)
                .OrderBy(l => l.ExpiryAt)
                .ToListAsync();

            // Meals still available is the remaining stock across the active listings
            var mealsAvailable = activeListings.Sum(l => l.QuantityTotal - l.QuantityReserved);

            // Reservations today: today's pickups for this store only, cancelled excluded
            var reservationsToday = await _db.Reservations
                .AsNoTracking()
                .CountAsync(r => r.FoodListing.StoreId == storeId
                    && r.Status != ReservationStatus.Cancelled
                    && r.PickUpFrom.Date == nowPh.Date);

            // Recent reservations: the 2 newest for this store's listings, any status
            var recentReservations = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.FoodListing)
                .Where(r => r.FoodListing.StoreId == storeId)
                .OrderByDescending(r => r.CreatedAt)
                .Take(2)
                .ToListAsync();

            ViewBag.StoreName = store.Name;
            ViewBag.StoreAddress = store.Address;
            ViewBag.ActiveListingCount = activeListings.Count;
            ViewBag.MealsAvailable = mealsAvailable;
            ViewBag.ReservationsToday = reservationsToday;
            ViewBag.RecentReservations = recentReservations;

            return View(activeListings);

        }

        // GET: /Store/Reservations
        // Lists reservations for the signed-in store only, with pending work at the top.
        [HttpGet]
        public async Task<IActionResult> Reservations()
        {
            // The store id comes from the cookie claim, never from the URL
            if (!TryGetStoreId(out var storeId))
            {
                return Forbid();
            }

            var store = await _db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.StoreId == storeId);

            if (store == null)
            {
                return Forbid();
            }

            // Filtering through FoodListing doubles as the ownership check
            var reservations = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.FoodListing)
                .Where(r => r.FoodListing.StoreId == storeId)
                // Pending rows first, then the pickup window closest to now
                .OrderBy(r => r.Status == ReservationStatus.Pending ? 0 : 1)
                .ThenBy(r => r.PickUpFrom)
                .ToListAsync();

            // Stat cards count every row for the store, independent of any filter
            ViewBag.TotalCount = reservations.Count;
            ViewBag.PendingCount = reservations.Count(r => r.Status == ReservationStatus.Pending);
            ViewBag.PickedUpCount = reservations.Count(r => r.Status == ReservationStatus.PickedUp);
            ViewBag.CancelledCount = reservations.Count(r => r.Status == ReservationStatus.Cancelled);
            ViewBag.StoreName = store.Name;
            ViewBag.StoreAddress = store.Address;

            return View(reservations);
        }

        // POST: /Store/Reservations/MarkPickedUp/:id
        // Pending -> PickedUp. Stock was already deducted at reservation time, so nothing is restored here.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkPickedUp(int id)
        {
            if (!TryGetStoreId(out var storeId))
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return NotFound();
            }

            // A stale cookie must not open a transaction
            if (!await _db.Stores.AnyAsync(s => s.StoreId == storeId))
            {
                return Forbid();
            }

            // Serializable isolation plus the Pending re-check below make a double submit a no-op
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            // Load the reservation only when it belongs to one of this store's listings
            var reservation = await _db.Reservations
                .Include(r => r.FoodListing)
                .FirstOrDefaultAsync(r => r.ReservationId == id && r.FoodListing.StoreId == storeId);

            if (reservation == null)
            {
                return NotFound();
            }

            // Only Pending reservations can move (BR-10)
            if (reservation.Status != ReservationStatus.Pending)
            {
                TempData["Error"] = "Only pending reservations can be marked as picked up.";
                return RedirectToAction(nameof(Reservations));
            }

            reservation.Status = ReservationStatus.PickedUp;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = $"{reservation.PickUpCode} marked as picked up.";
            return RedirectToAction(nameof(Reservations));
        }

        // POST: /Store/Reservations/Cancel/:id
        // Pending -> Cancelled, returning the held quantity to the listing (BR-11).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (!TryGetStoreId(out var storeId))
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return NotFound();
            }

            // A stale cookie must not open a transaction
            if (!await _db.Stores.AnyAsync(s => s.StoreId == storeId))
            {
                return Forbid();
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var reservation = await _db.Reservations
                .Include(r => r.FoodListing)
                .FirstOrDefaultAsync(r => r.ReservationId == id && r.FoodListing.StoreId == storeId);

            if (reservation == null)
            {
                return NotFound();
            }

            if (reservation.Status != ReservationStatus.Pending)
            {
                TempData["Error"] = "Only pending reservations can be cancelled.";
                return RedirectToAction(nameof(Reservations));
            }

            // Give the held stock back; clamped so the counter can never drift below zero
            var listing = reservation.FoodListing;
            listing.QuantityReserved = Math.Max(0, listing.QuantityReserved - reservation.QuantityReserved);

            // A sold-out listing becomes available again, but an expired one stays expired
            if (listing.Status == ListingStatus.SoldOut && listing.ExpiryAt > DateTimeHelper.NowPh)
            {
                listing.Status = ListingStatus.Available;
            }

            reservation.Status = ReservationStatus.Cancelled;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = $"{reservation.PickUpCode} cancelled. Stock has been returned to the listing.";
            return RedirectToAction(nameof(Reservations));
        }

        // Reads the store id claim; false when the cookie carries no usable id
        private bool TryGetStoreId(out int storeId) =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out storeId) && storeId > 0;
    }
}
