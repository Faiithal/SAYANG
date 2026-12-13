using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using Microsoft.AspNetCore.Authorization;

namespace SAYANG.Web.Controllers
{
    // Login required (role gating deferred)
    [Authorize]
    // Controller responsible for the buyer-facing food browsing, details, reservation checkout, and receipt workflow
    public class BrowseFoodController : Controller
    {
        // =====================================================================
        // TEMPORARY MOCK DATA: Hardcoded buyer ID until authentication is implemented.
        // Delete this constant and EnsureDummyBuyerAsync() after testing / auth setup.
        // =====================================================================
        private const int MockBuyerId = 1;

        // Database context injected via constructor dependency injection
        private readonly ApplicationDbContext _db;

        // Constructor receiving the EF Core ApplicationDbContext
        public BrowseFoodController(ApplicationDbContext db)
        {
            // Store the injected database context for querying and saving entities
            _db = db;
        }

        // GET: /BrowseFood
        // Returns a catalog view of currently available food listings from FoodListings.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var nowPh = DateTimeHelper.NowPh;

            // Query all available, non-expired listings with remaining stock, ordered by store and food name
            var listings = (await GetAvailableListingsAsync(nowPh))
                .OrderBy(l => l.Store.Name)
                .ThenBy(l => l.FoodName)
                .ToList();

            // Pass the list of FoodListing entities directly to Views/BrowseFood/Index.cshtml
            return View(listings);
        }

        // GET: /BrowseFood/Details/:id
        // Displays details for a specific food listing only if it is still available.
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            // Reject non-positive IDs immediately with 404 Not Found
            if (id <= 0)
            {
                return NotFound();
            }

            var nowPh = DateTimeHelper.NowPh;

            // Fetch the listing only if it is Available, has remaining stock, and is not expired
            var listing = (await GetAvailableListingsAsync(nowPh))
                .FirstOrDefault(l => l.ListingId == id);

            // Return 404 Not Found if the listing does not exist or is no longer available
            if (listing == null)
            {
                return NotFound();
            }

            // Render Views/BrowseFood/Details.cshtml with the FoodListing entity
            return View(listing);
        }

        // GET: /BrowseFood/Reserve/:id?quantity=X
        // Validates quantity passed from Details and displays the reservation checkout form (200 OK).
        // Returns an error page / HTTP error status if id or quantity is invalid.
        [HttpGet]
        public async Task<IActionResult> Reserve(int id, int quantity)
        {
            // Validate the listing ID
            if (id <= 0)
            {
                return BadRequestError("Invalid food listing ID.");
            }

            var nowPh = DateTimeHelper.NowPh;

            // Load the listing only if it is still Available, has stock, and has not expired
            var listing = (await GetAvailableListingsAsync(nowPh))
                .FirstOrDefault(l => l.ListingId == id);

            // Return 404 error page if the listing does not exist or is unavailable
            if (listing == null)
            {
                return NotFoundError("This food listing is no longer available.");
            }

            // Calculate how many units are left to reserve
            var remaining = listing.QuantityTotal - listing.QuantityReserved;

            // Validate that the requested quantity is between 1 and the remaining stock
            if (quantity < 1 || quantity > remaining)
            {
                return BadRequestError($"Invalid reservation quantity. Please choose between 1 and {remaining} available item(s).");
            }

            // Build the list of valid pickup dates from today (or tomorrow) up until ExpiryAt
            var availableDates = BuildAvailablePickupDates(nowPh, listing.PickUpFrom, listing.PickUpBy, listing.ExpiryAt);

            // Ensure there is at least one valid pickup date window left before expiry
            if (availableDates.Count == 0)
            {
                return NotFoundError("This food listing is no longer available.");
            }

            // Ensure the dummy buyer record exists and pre-fill recipient details
            var buyer = await EnsureDummyBuyerAsync();

            // Pass UI/form state via ViewBag since we are not using a ViewModel
            ViewBag.QuantityReserved = quantity;
            ViewBag.AvailablePickupDates = availableDates;
            ViewBag.SelectedPickupDate = availableDates[0].Value;
            ViewBag.RecipientName = buyer.Name;
            ViewBag.RecipientPhone = string.Empty;
            ViewBag.RecipientEmail = buyer.Email;

            // Return 200 OK with Views/BrowseFood/Reserve.cshtml
            return View(listing);
        }

        // POST: /BrowseFood/Reserve/:id
        // Validates listing, stock, recipient form, updates FoodListings, creates Pending Reservation,
        // generates a unique SYG-MMDD-NNN pickup code, and redirects to Receipt/:id.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reserve(
            int id,
            int quantityReserved,
            string recipientName,
            string recipientPhone,
            string recipientEmail,
            string selectedPickupDate)
        {
            // Validate the route listing ID
            if (id <= 0)
            {
                return BadRequestError("Invalid food listing ID.");
            }

            var nowPh = DateTimeHelper.NowPh;

            // Start a database transaction that use Serializable isolation to prevent concurrent over-reservation of the last items
            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            // Query the listing with its Store (tracked for updating QuantityReserved and Status)
            var listing = await _db.FoodListings
                .Include(l => l.Store)
                .FirstOrDefaultAsync(l => l.ListingId == id);

            // Validate listing existence, Available status, and non-expired timestamp
            if (listing == null || listing.Status != ListingStatus.Available || listing.ExpiryAt <= nowPh)
            {
                return NotFoundError("This food listing is no longer available or has expired.");
            }

            // Compute remaining quantity left
            var remaining = listing.QuantityTotal - listing.QuantityReserved;

            // Validate available quantity against the requested quantity
            if (remaining <= 0)
            {
                ModelState.AddModelError("quantityReserved", "This listing is already sold out.");
            }
            else if (quantityReserved < 1 || quantityReserved > remaining)
            {
                ModelState.AddModelError("quantityReserved", $"Only {remaining} item(s) remaining.");
            }

            // Validate RecipientName
            if (string.IsNullOrWhiteSpace(recipientName))
            {
                ModelState.AddModelError("recipientName", "Recipient name is required.");
            }
            else if (recipientName.Trim().Length > 100)
            {
                ModelState.AddModelError("recipientName", "Recipient name cannot exceed 100 characters.");
            }

            // Validate RecipientPhone using DataAnnotations PhoneAttribute
            var phoneValidator = new PhoneAttribute();
            if (string.IsNullOrWhiteSpace(recipientPhone))
            {
                ModelState.AddModelError("recipientPhone", "Recipient mobile number is required.");
            }
            else if (recipientPhone.Trim().Length > 13 || !phoneValidator.IsValid(recipientPhone.Trim()))
            {
                ModelState.AddModelError("recipientPhone", "Please enter a valid mobile number (max 13 characters).");
            }

            // Validate RecipientEmail using DataAnnotations EmailAddressAttribute
            var emailValidator = new EmailAddressAttribute();
            if (string.IsNullOrWhiteSpace(recipientEmail))
            {
                ModelState.AddModelError("recipientEmail", "Recipient email address is required.");
            }
            else if (!emailValidator.IsValid(recipientEmail.Trim()))
            {
                ModelState.AddModelError("recipientEmail", "Please enter a valid email address.");
            }

            // Rebuild valid pickup date options to validate the submitted dropdown selection
            var availableDates = BuildAvailablePickupDates(nowPh, listing.PickUpFrom, listing.PickUpBy, listing.ExpiryAt);

            // Validate that the selected pickup date is one of the allowed dates in the window
            if (!DateOnly.TryParseExact(selectedPickupDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedPickupDate)
                || !availableDates.Any(d => d.Value == selectedPickupDate))
            {
                ModelState.AddModelError("selectedPickupDate", "Please select a valid pickup date within the listing window.");
            }

            // If any validation failed, repopulate ViewBag and re-render the Reserve form
            if (!ModelState.IsValid)
            {
                ViewBag.QuantityReserved = Math.Clamp(quantityReserved, 1, Math.Max(1, remaining));
                ViewBag.AvailablePickupDates = availableDates;
                ViewBag.SelectedPickupDate = selectedPickupDate;
                ViewBag.RecipientName = recipientName;
                ViewBag.RecipientPhone = recipientPhone;
                ViewBag.RecipientEmail = recipientEmail;
                return View(listing);
            }

            // Retrieve (or seed) the hardcoded dummy buyer ID until authentication is implemented
            var buyer = await EnsureDummyBuyerAsync();

            // Combine the selected pickup date with the listing's daily pickup start and end times
            var pickUpFrom = parsedPickupDate.ToDateTime(listing.PickUpFrom);
            var pickUpBy = listing.PickUpBy <= listing.PickUpFrom
                ? parsedPickupDate.AddDays(1).ToDateTime(listing.PickUpBy)
                : parsedPickupDate.ToDateTime(listing.PickUpBy);

            // Generate a unique 12-character pickup code in SYG-MMDD-NNN format
            var pickUpCode = await GenerateUniquePickUpCodeAsync(parsedPickupDate);

            // Handle the edge case where all 999 pickup codes for this date are exhausted
            if (pickUpCode == null)
            {
                ModelState.AddModelError("selectedPickupDate", "No pickup slots remain for the selected date. Please choose another pickup date.");
                ViewBag.QuantityReserved = Math.Clamp(quantityReserved, 1, Math.Max(1, remaining));
                ViewBag.AvailablePickupDates = availableDates;
                ViewBag.SelectedPickupDate = selectedPickupDate;
                ViewBag.RecipientName = recipientName;
                ViewBag.RecipientPhone = recipientPhone;
                ViewBag.RecipientEmail = recipientEmail;
                return View(listing);
            }

            // Deduct available stock by incrementing QuantityReserved
            listing.QuantityReserved += quantityReserved;

            // Mark the listing as SoldOut if all units have now been reserved
            if (listing.QuantityReserved >= listing.QuantityTotal)
            {
                listing.Status = ListingStatus.SoldOut;
            }

            // Create the new Pending reservation record with DiscountedPrice * QuantityReserved
            var reservation = new Reservation
            {
                ListingId = listing.ListingId,
                BuyerId = buyer.BuyerId,
                QuantityReserved = quantityReserved,
                TotalAmount = listing.DiscountedPrice * quantityReserved,
                PickUpCode = pickUpCode,
                PickUpFrom = pickUpFrom,
                PickUpBy = pickUpBy,
                Status = ReservationStatus.Pending,
                CreatedAt = nowPh,
                RecipientName = recipientName.Trim(),
                RecipientPhone = recipientPhone.Trim(),
                RecipientEmail = recipientEmail.Trim()
            };

            // Stage the reservation insert and save both FoodListing and Reservation changes
            _db.Reservations.Add(reservation);
            await _db.SaveChangesAsync();

            // Commit the database transaction
            await transaction.CommitAsync();

            // Redirect to GET /BrowseFood/Receipt/:id to display the receipt
            return RedirectToAction(nameof(Receipt), new { id = reservation.ReservationId });
        }

        // GET: /BrowseFood/Receipt/:id
        // Validates the reservation ID and displays the reservation receipt (200 OK).
        [HttpGet]
        public async Task<IActionResult> Receipt(int id)
        {
            // Validate that the reservation ID is positive
            if (id <= 0)
            {
                return NotFoundError("Invalid reservation ID.");
            }

            // Ensure dummy buyer exists to scope the receipt lookup to the current buyer
            var buyer = await EnsureDummyBuyerAsync();

            // Load the reservation with its associated FoodListing and Store
            var reservation = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.FoodListing)
                .ThenInclude(l => l.Store)
                .FirstOrDefaultAsync(r => r.ReservationId == id && r.BuyerId == buyer.BuyerId);

            // Return 404 error page if the reservation does not exist
            if (reservation == null)
            {
                return NotFoundError("Reservation receipt not found.");
            }

            // Render Views/BrowseFood/Receipt.cshtml (200 OK) with the Reservation entity
            return View(reservation);
        }

        // Private Helper Methods

        // Returns every listing that is Available, has stock left, is not expired, and still has at least one valid pickup day inside its window.
        private async Task<List<FoodListing>> GetAvailableListingsAsync(DateTime nowPh)
        {
            // Coarse filter that SQL Server can translate: status, remaining stock, and expiry can all be evaluated database-side
            var candidates = await _db.FoodListings
                .AsNoTracking()
                .Include(l => l.Store)
                .Where(l => l.Status == ListingStatus.Available
                    && (l.QuantityTotal - l.QuantityReserved) > 0
                    && l.ExpiryAt > nowPh)
                .ToListAsync();

            return candidates
                .Where(l => BuildAvailablePickupDates(nowPh, l.PickUpFrom, l.PickUpBy, l.ExpiryAt).Count > 0)
                .ToList();
        }

        // Builds dropdown options for each valid pickup day from today (or tomorrow if today's window ended) up to ExpiryAt
        private static List<SelectListItem> BuildAvailablePickupDates(
            DateTime nowPh,
            TimeOnly pickUpFromTime,
            TimeOnly pickUpByTime,
            DateTime expiryAt)
        {
            var today = DateOnly.FromDateTime(nowPh);
            var currentTime = TimeOnly.FromDateTime(nowPh);
            var isOvernight = pickUpByTime <= pickUpFromTime;

            // Start from yesterday if an overnight shift started last night and hasn't ended yet (e.g., 10 PM - 2 AM checked at 12:30 AM)
            var startDate = isOvernight && currentTime < pickUpByTime
                ? today.AddDays(-1)
                : today;

            // If same-day window has already ended, start checking from tomorrow
            if (!isOvernight && currentTime >= pickUpByTime)
            {
                startDate = today.AddDays(1);
            }

            var endDate = DateOnly.FromDateTime(expiryAt);
            var items = new List<SelectListItem>();
            var timeRange = $"{pickUpFromTime:h:mm tt}–{pickUpByTime:h:mm tt}";

            // Iterate day-by-day from startDate through endDate
            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                // Compute the pickup end DateTime for this candidate day (rolling into next day if overnight)
                var dayPickUpEnd = isOvernight
                    ? date.AddDays(1).ToDateTime(pickUpByTime)
                    : date.ToDateTime(pickUpByTime);

                // Only include this day if its pickup window finishes on or before the listing's ExpiryAt
                if (dayPickUpEnd > nowPh && dayPickUpEnd <= expiryAt)
                {
                    items.Add(new SelectListItem
                    {
                        Value = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        Text = $"{date:dd MMM yyyy} · {timeRange}"
                    });
                }
            }

            // Return the list of valid pickup date dropdown options
            return items;
        }

        // Generates a unique 12-character pickup code in SYG-MMDD-NNN format (e.g., SYG-1128-024)
        private async Task<string> GenerateUniquePickUpCodeAsync(DateOnly pickupDate)
        {
            // Format the month and day portion from the selected pickup date
            var mmdd = pickupDate.ToString("MMdd", CultureInfo.InvariantCulture);
            var prefix = $"SYG-{mmdd}-";

            // Load all existing codes for this MMDD in a single query
            var usedCodes = await _db.Reservations
                .Where(r => r.PickUpCode.StartsWith(prefix))
                .Select(r => r.PickUpCode)
                .ToHashSetAsync();

            // Collect all remaining unused 3-digit numbers (001-999)
            var available = Enumerable.Range(1, 999)
                .Select(n => $"{prefix}{n:D3}")
                .Where(code => !usedCodes.Contains(code))
                .ToList();

            // Handle in POST Reserve with ModelState.AddModelError
            if (available.Count == 0)
            {
                return null;
            }

            // Pick a random unused code
            return available[RandomNumberGenerator.GetInt32(available.Count)];
        }

        // =====================================================================
        // TEMPORARY MOCK BUYER SEEDER:
        // Creates a dummy Buyer record in the database if none exists so testing works out-of-the-box.
        // Delete this method once real Buyer authentication is implemented.
        // =====================================================================
        private async Task<Buyer> EnsureDummyBuyerAsync()
        {
            // First try to locate the hardcoded MockBuyerId (1)
            var buyer = await _db.Buyers.FirstOrDefaultAsync(b => b.BuyerId == MockBuyerId);
            if (buyer != null)
            {
                return buyer;
            }

            // Otherwise check if any buyer exists in the table
            buyer = await _db.Buyers.OrderBy(b => b.BuyerId).FirstOrDefaultAsync();
            if (buyer != null)
            {
                return buyer;
            }

            // Create and save a dummy buyer record for testing
            buyer = new Buyer
            {
                Name = "Ana Santos",
                Email = "ana@example.com",
                Password = "DummyPassword123!",
                CreatedAt = DateTimeHelper.NowPh
            };

            _db.Buyers.Add(buyer);
            await _db.SaveChangesAsync();

            return buyer;
        }

        // Returns a 400 Bad Request status with the shared Error view
        private IActionResult BadRequestError(string message)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ViewData["ErrorMessage"] = message;
            return View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        // Returns a 404 Not Found status with the shared Error view
        private IActionResult NotFoundError(string message)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            ViewData["ErrorMessage"] = message;
            return View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
