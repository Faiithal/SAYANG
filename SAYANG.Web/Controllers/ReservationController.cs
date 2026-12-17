using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

namespace SAYANG.Web.Controllers
{
    // Buyer-only history of the signed-in buyer's reservations, with status filters and counts.
    [Authorize(Roles = "Buyer")]
    public class ReservationController : Controller
    {
        // Database context injected via constructor dependency injection
        private readonly ApplicationDbContext _db;

        public ReservationController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Reservation/MyReservations?status=Pending
        // Lists only the signed-in buyer's reservations and the counts shown on the filter buttons.
        [HttpGet]
        public async Task<IActionResult> MyReservations(string? status)
        {
            // The buyer id comes from the cookie claim, never from the URL (TDD §9 tenant isolation)
            if (!TryGetBuyerId(out var buyerId))
            {
                return Forbid();
            }

            // A stale cookie returns Forbid instead of an empty list
            if (!await _db.Buyers.AnyAsync(b => b.BuyerId == buyerId))
            {
                return Forbid();
            }

            // One query loads every reservation this buyer owns, with the listing and store the cards display
            var reservations = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.FoodListing)
                .ThenInclude(l => l.Store)
                .Where(r => r.BuyerId == buyerId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            // Counts are taken before filtering, so the button labels stay stable while a filter is applied
            ViewBag.AllCount = reservations.Count;
            ViewBag.PendingCount = reservations.Count(r => r.Status == ReservationStatus.Pending);
            ViewBag.CancelledCount = reservations.Count(r => r.Status == ReservationStatus.Cancelled);
            ViewBag.PickedUpCount = reservations.Count(r => r.Status == ReservationStatus.PickedUp);

            // A missing or unknown status falls back to All instead of erroring
            ViewBag.SelectedStatus = status;
            if (Enum.TryParse<ReservationStatus>(status, ignoreCase: true, out var selected))
            {
                reservations = reservations.Where(r => r.Status == selected).ToList();
            }

            // Views/Reservation/MyReservations.cshtml renders the filtered list
            return View(reservations);
        }

        // Reads the buyer id claim; false when the cookie carries no usable id
        private bool TryGetBuyerId(out int buyerId) =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out buyerId) && buyerId > 0;
    }
}
