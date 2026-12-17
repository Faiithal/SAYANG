using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

namespace SAYANG.Web.Controllers
{
    // Buyer landing page: available listings and the signed-in buyer's newest reservations.
    [Authorize(Roles = "Buyer")]
    public class BuyerController : Controller
    {
        private readonly ApplicationDbContext _db;

        public BuyerController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Buyer/Dashboard
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            // The buyer id comes from the cookie claim, never from the URL
            if (!TryGetBuyerId(out var buyerId))
            {
                return Forbid();
            }

            // Load the buyer for the welcome copy; a stale cookie gets Forbid
            var buyer = await _db.Buyers.AsNoTracking().FirstOrDefaultAsync(b => b.BuyerId == buyerId);
            if (buyer == null)
            {
                return Forbid();
            }

            var nowPh = DateTimeHelper.NowPh;

            // Recent listings: available, not expired, stock left — newest first, 4 cards
            var listings = await _db.FoodListings
                .AsNoTracking()
                .Include(l => l.Store)
                .Where(l => l.Status == ListingStatus.Available
                    && l.ExpiryAt > nowPh
                    && (l.QuantityTotal - l.QuantityReserved) > 0)
                .OrderByDescending(l => l.CreatedAt)
                .Take(4)
                .ToListAsync();

            // Recent reservations: only this buyer's rows, newest first, 2 cards
            var recentReservations = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.FoodListing)
                .ThenInclude(l => l.Store)
                .Where(r => r.BuyerId == buyerId)
                .OrderByDescending(r => r.CreatedAt)
                .Take(2)
                .ToListAsync();

            ViewBag.BuyerName = buyer.Name;
            ViewBag.RecentReservations = recentReservations;

            return View(listings);
        }

        // Reads the buyer id claim; false when the cookie carries no usable id
        private bool TryGetBuyerId(out int buyerId) =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out buyerId) && buyerId > 0;
    }
}
