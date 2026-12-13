using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register the database context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// =====================================================================
// TEMPORARY MOCK SEED DATA FOR TESTING BROWSEFOOD
// Delete this entire block once you are done testing.
// =====================================================================
using (var scope = app.Services.CreateScope())
{
    // Resolve ApplicationDbContext from the DI container
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var nowPh = SAYANG.Web.Models.DateTimeHelper.NowPh;

    // 1. Seed a dummy Buyer if none exists yet
    if (!db.Buyers.Any())
    {
        db.Buyers.Add(new SAYANG.Web.Models.Buyer
        {
            Name = "Ana Santos",
            Email = "ana@example.com",
            Password = "DummyPassword123!",
            CreatedAt = nowPh
        });
        db.SaveChanges();
    }

    // 2. Seed dummy Stores and FoodListings if FoodListings is empty
    if (!db.FoodListings.Any())
    {
        // Create sample partner stores
        var lutongBahay = new SAYANG.Web.Models.Store
        {
            Name = "Lutong Bahay Kitchen",
            Address = "Manila",
            Email = "lutongbahay@example.com",
            Password = "DummyPassword123!",
            CreatedAt = nowPh
        };

        var dailyBread = new SAYANG.Web.Models.Store
        {
            Name = "The Daily Bread",
            Address = "Manila",
            Email = "dailybread@example.com",
            Password = "DummyPassword123!",
            CreatedAt = nowPh
        };


        // Save stores first so their generated StoreId values are populated
        db.Stores.AddRange(lutongBahay, dailyBread);
        db.SaveChanges();

        // Set a future expiry date (3 days from now at 9:00 PM) so pickup dates are always valid
        var expiryThreeDays = nowPh.Date.AddDays(3).AddHours(21);

        // Create sample available food listings (allergens included in Description)
        db.FoodListings.AddRange(
            new SAYANG.Web.Models.FoodListing
            {
                StoreId = lutongBahay.StoreId,
                FoodName = "Sizzling sisig rice meal",
                Description = "A hearty serving of sizzling sisig with steamed rice and calamansi. What's included: Sisig, steamed rice, and calamansi. Allergens: Contains egg and soy.",
                QuantityTotal = 5,
                QuantityReserved = 2,
                OriginalPrice = 240m,
                DiscountedPrice = 120m,
                PickUpFrom = new TimeOnly(17, 0),
                PickUpBy = new TimeOnly(19, 0),
                Status = SAYANG.Web.Models.ListingStatus.Available,
                ExpiryAt = expiryThreeDays,
                CreatedAt = nowPh
            },

            new SAYANG.Web.Models.FoodListing
            {
                StoreId = dailyBread.StoreId,
                FoodName = "Freshly baked pastry box",
                Description = "Assorted croissants, danishes, and brioche baked fresh this morning. Allergens: Contains wheat, dairy, and eggs.",
                QuantityTotal = 5,
                QuantityReserved = 0,
                OriginalPrice = 180m,
                DiscountedPrice = 90m,
                PickUpFrom = new TimeOnly(18, 0),
                PickUpBy = new TimeOnly(20, 0),
                Status = SAYANG.Web.Models.ListingStatus.Available,
                ExpiryAt = expiryThreeDays,
                CreatedAt = nowPh
            }
        );

        db.SaveChanges();
    }
}

app.Run();
