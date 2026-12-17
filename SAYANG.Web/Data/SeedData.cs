using Microsoft.AspNetCore.Identity;
using SAYANG.Web.Models;

namespace SAYANG.Web.Data
{
    // Demo data so a fresh database shows buyer and store pages without manual setup.
    public static class SeedData
    {
        public static void Seed(ApplicationDbContext db)
        {
            var nowPh = DateTimeHelper.NowPh;
            const string seedPassword = "DummyPassword123!";

            // 1. Buyer
            var buyer = db.Buyers.FirstOrDefault();
            if (buyer == null)
            {
                buyer = new Buyer { Name = "Ana Santos", Email = "ana@example.com", CreatedAt = nowPh };
                buyer.Password = new PasswordHasher<Buyer>().HashPassword(buyer, seedPassword);
                db.Buyers.Add(buyer);
                db.SaveChanges();
            }

            // 2. Stores and listings
            if (!db.FoodListings.Any())
            {
                var lutongBahay = new Store { Name = "Lutong Bahay Kitchen", Address = "Manila", Email = "lutongbahay@example.com", CreatedAt = nowPh };
                lutongBahay.Password = new PasswordHasher<Store>().HashPassword(lutongBahay, seedPassword);
                var dailyBread = new Store { Name = "The Daily Bread", Address = "Manila", Email = "dailybread@example.com", CreatedAt = nowPh };
                dailyBread.Password = new PasswordHasher<Store>().HashPassword(dailyBread, seedPassword);

                db.Stores.AddRange(lutongBahay, dailyBread);
                db.SaveChanges();

                var expiryThreeDays = nowPh.Date.AddDays(3).AddHours(21);

                db.FoodListings.AddRange(
                    new FoodListing
                    {
                        StoreId = lutongBahay.StoreId,
                        FoodName = "Sizzling sisig rice meal",
                        Description = "A hearty serving of sizzling sisig with steamed rice and calamansi. What's included: Sisig, steamed rice, and calamansi. Allergens: Contains egg and soy.",
                        QuantityTotal = 5,
                        QuantityReserved = 2, // Pending 1 + PickedUp 1 below
                        OriginalPrice = 240m,
                        DiscountedPrice = 120m,
                        PickUpFrom = new TimeOnly(17, 0),
                        PickUpBy = new TimeOnly(19, 0),
                        Status = ListingStatus.Available,
                        ExpiryAt = expiryThreeDays,
                        CreatedAt = nowPh
                    },
                    new FoodListing
                    {
                        StoreId = dailyBread.StoreId,
                        FoodName = "Freshly baked pastry box",
                        Description = "Assorted croissants, danishes, and brioche baked fresh this morning. Allergens: Contains wheat, dairy, and eggs.",
                        QuantityTotal = 5,
                        QuantityReserved = 1, // Pending 1 below; the Cancelled row returned its stock
                        OriginalPrice = 180m,
                        DiscountedPrice = 90m,
                        PickUpFrom = new TimeOnly(18, 0),
                        PickUpBy = new TimeOnly(20, 0),
                        Status = ListingStatus.Available,
                        ExpiryAt = expiryThreeDays,
                        CreatedAt = nowPh
                    });
                db.SaveChanges();
            }

            // 3. Demo reservations in all three states, matching the listings' QuantityReserved
            if (!db.Reservations.Any())
            {
                var sisig = db.FoodListings.FirstOrDefault(l => l.FoodName == "Sizzling sisig rice meal");
                var pastry = db.FoodListings.FirstOrDefault(l => l.FoodName == "Freshly baked pastry box");
                if (sisig == null || pastry == null) return;

                var today = DateOnly.FromDateTime(nowPh);
                var tomorrow = today.AddDays(1);
                var yesterday = today.AddDays(-1);

                db.Reservations.AddRange(
                    NewReservation(sisig, buyer.BuyerId, ReservationStatus.Pending, "SYG-" + tomorrow.ToString("MMdd") + "-001", tomorrow, 1, "Ana Santos", "ana@example.com"),
                    NewReservation(sisig, buyer.BuyerId, ReservationStatus.PickedUp, "SYG-" + yesterday.ToString("MMdd") + "-001", yesterday, 1, "Ana Santos", "ana@example.com"),
                    NewReservation(pastry, buyer.BuyerId, ReservationStatus.Pending, "SYG-" + tomorrow.ToString("MMdd") + "-002", tomorrow, 1, "Ana Santos", "ana@example.com"),
                    NewReservation(pastry, buyer.BuyerId, ReservationStatus.Cancelled, "SYG-" + today.ToString("MMdd") + "-001", today, 1, "Ana Santos", "ana@example.com"));
                db.SaveChanges();
            }
        }

        private static Reservation NewReservation(
            FoodListing listing,
            int buyerId,
            ReservationStatus status,
            string code,
            DateOnly pickupDay,
            int quantity,
            string name,
            string email) => new()
            {
                ListingId = listing.ListingId,
                BuyerId = buyerId,
                QuantityReserved = quantity,
                TotalAmount = listing.DiscountedPrice * quantity,
                PickUpCode = code,
                PickUpFrom = pickupDay.ToDateTime(listing.PickUpFrom),
                PickUpBy = pickupDay.ToDateTime(listing.PickUpBy),
                Status = status,
                CreatedAt = DateTimeHelper.NowPh,
                RecipientName = name,
                RecipientPhone = "09171234567",
                RecipientEmail = email
            };
    }
}
