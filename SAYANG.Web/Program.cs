using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Data;
using SAYANG.Web.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register the database context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Cookie sign-in for both roles; the cookie carries role/id/name claims.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "SAYANG.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
    });

// [Authorize] uses the default policy; no named policies are needed yet.
builder.Services.AddAuthorization();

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

// Authentication must run before authorization so [Authorize] can read the cookie.
app.UseAuthentication();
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

    // One seed password, hashed before it is stored.
    const string seedPassword = "DummyPassword123!";

    // 1. Seed a dummy Buyer if none exists yet
    if (!db.Buyers.Any())
    {
        var buyer = new Buyer
        {
            Name = "Ana Santos",
            Email = "ana@example.com",
            CreatedAt = nowPh
        };

        // Store only the hash, exactly like the registration form does
        buyer.Password = new PasswordHasher<Buyer>().HashPassword(buyer, seedPassword);
        db.Buyers.Add(buyer);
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
            CreatedAt = nowPh
        };
        lutongBahay.Password = new PasswordHasher<Store>().HashPassword(lutongBahay, seedPassword);

        var dailyBread = new SAYANG.Web.Models.Store
        {
            Name = "The Daily Bread",
            Address = "Manila",
            Email = "dailybread@example.com",
            CreatedAt = nowPh
        };
        dailyBread.Password = new PasswordHasher<Store>().HashPassword(dailyBread, seedPassword);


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
