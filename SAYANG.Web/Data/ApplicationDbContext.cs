using Microsoft.EntityFrameworkCore;
using SAYANG.Web.Models;

namespace SAYANG.Web.Data
{
    public class ApplicationDbContext : DbContext 
    {
        // Constructor accepting configuration options
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // Exposes tables for LINQ queries and saving changes
        public DbSet<Buyer> Buyers { get; set; } = null!;
        public DbSet<Store> Stores { get; set; } = null!;
        public DbSet<FoodListing> FoodListings { get; set; } = null!;
        public DbSet<Reservation> Reservations { get; set; } = null!;

        // Hook called by EF Core when building the database schema model and generating migrations
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Runs default base configuration first
            base.OnModelCreating(modelBuilder);

            // Adds a SQL UNIQUE index to prevent same email for multiple buyers
            modelBuilder.Entity<Buyer>()
                .HasIndex(b => b.Email)
                .IsUnique();

            // Adds a SQL UNIQUE index to prevent same email for multiple stores
            modelBuilder.Entity<Store>()
                .HasIndex(s => s.Email)
                .IsUnique();

            // Converts ListingStatus to string
            modelBuilder.Entity<FoodListing>()
                .Property(l => l.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            // Converts ReservationStatus to string
            modelBuilder.Entity<Reservation>()
                .Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            // Configures the Stores (one) to FoodListings (many) relationship
            modelBuilder.Entity<FoodListing>()
                .HasOne(l => l.Store)
                .WithMany(s => s.FoodListings)
                .HasForeignKey(l => l.StoreId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configures the FoodListings (one) to Reservations (many) relationship
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.FoodListing)
                .WithMany(l => l.Reservations)
                .HasForeignKey(r => r.ListingId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configures the Buyers (one) to Reservations (many) relationship
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Buyer)
                .WithMany(b => b.Reservations)
                .HasForeignKey(r => r.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
