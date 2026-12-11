using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;

namespace SAYANG.Web.Controllers
{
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
            var listings = await AvailableListingsQuery(nowPh)
                .OrderBy(l => l.Store.Name)
                .ThenBy(l => l.FoodName)
                .ToListAsync();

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
            var listing = await AvailableListingsQuery(nowPh)
                .FirstOrDefaultAsync(l => l.ListingId == id);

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
            var listing = await AvailableListingsQuery(nowPh)
                .FirstOrDefaultAsync(l => l.ListingId == id);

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
                return BadRequestError("No valid pickup dates remain before this listing expires.");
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

            // Start a database transaction so quantity update and reservation insert happen atomically
            await using var transaction = await _db.Database.BeginTransactionAsync();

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
                ViewBag.QuantityReserved = quantityReserved;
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
            var pickUpBy = parsedPickupDate.ToDateTime(listing.PickUpBy);

            // Generate a unique 12-character pickup code in SYG-MMDD-NNN format
            var pickUpCode = await GenerateUniquePickUpCodeAsync(parsedPickupDate);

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

        // Returns a base query for FoodListings that are Available, have stock remaining, and have not expired
        private IQueryable<FoodListing> AvailableListingsQuery(DateTime nowPh) =>
            _db.FoodListings
                .AsNoTracking()
                .Include(l => l.Store)
                .Where(l => l.Status == ListingStatus.Available
                            && (l.QuantityTotal - l.QuantityReserved) > 0
                            && l.ExpiryAt > nowPh);

        // Builds dropdown options for each valid pickup day from today (or tomorrow if today's window ended) up to ExpiryAt
        private static List<SelectListItem> BuildAvailablePickupDates(
            DateTime nowPh,
            TimeOnly pickUpFromTime,
            TimeOnly pickUpByTime,
            DateTime expiryAt)
        {
            // Determine the starting calendar date (today if pickup window hasn't ended yet, otherwise tomorrow)
            var startDate = DateOnly.FromDateTime(nowPh);
            if (TimeOnly.FromDateTime(nowPh) >= pickUpByTime)
            {
                startDate = startDate.AddDays(1);
            }

            // Determine the final calendar date from the listing's ExpiryAt
            var endDate = DateOnly.FromDateTime(expiryAt);
            var items = new List<SelectListItem>();

            // Format the daily pickup time range once for display (e.g., "5:00 PM–7:00 PM")
            var timeRange = $"{pickUpFromTime:h:mm tt}–{pickUpByTime:h:mm tt}";

            // Iterate day-by-day from startDate through endDate
            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                // Compute the pickup end DateTime for this candidate day
                var dayPickUpEnd = date.ToDateTime(pickUpByTime);

                // Only include this day if its pickup window finishes on or before the listing's ExpiryAt
                if (dayPickUpEnd <= expiryAt)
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

            // Try random 3-digit numbers until a unique code is found in the Reservations table
            for (var attempt = 0; attempt < 1000; attempt++)
            {
                // Generate a random number from 1 to 999 formatted as 3 zero-padded digits
                var number = RandomNumberGenerator.GetInt32(1, 1000);
                var code = $"SYG-{mmdd}-{number:D3}";

                // Check if this pickup code already exists in the database
                var exists = await _db.Reservations.AnyAsync(r => r.PickUpCode == code);
                if (!exists)
                {
                    return code;
                }
            }

            // Fallback sequential scan if random attempts collided
            for (var n = 1; n <= 999; n++)
            {
                var code = $"SYG-{mmdd}-{n:D3}";
                var exists = await _db.Reservations.AnyAsync(r => r.PickUpCode == code);
                if (!exists)
                {
                    return code;
                }
            }

            // Throw if all 999 codes for that MMDD date are exhausted
            throw new InvalidOperationException($"Unable to generate a unique pickup code for {mmdd}.");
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
