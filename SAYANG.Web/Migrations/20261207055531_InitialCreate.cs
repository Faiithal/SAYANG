using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAYANG.Web.Migrations;

/// <inheritdoc />
public partial class _20261207055531_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Buyers",
            columns: table => new
            {
                BuyerId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Email = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Password = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Buyers", x => x.BuyerId);
            });

        migrationBuilder.CreateTable(
            name: "Stores",
            columns: table => new
            {
                StoreId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Address = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Email = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Password = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Stores", x => x.StoreId);
            });

        migrationBuilder.CreateTable(
            name: "FoodListings",
            columns: table => new
            {
                ListingId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StoreId = table.Column<int>(type: "int", nullable: false),
                FoodName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                QuantityTotal = table.Column<int>(type: "int", nullable: false),
                QuantityAvailable = table.Column<int>(type: "int", nullable: false),
                OriginalPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                DiscountedPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                PickUpFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                PickUpBy = table.Column<DateTime>(type: "datetime2", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ExpiryAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FoodListings", x => x.ListingId);
                table.ForeignKey(
                    name: "FK_FoodListings_Stores_StoreId",
                    column: x => x.StoreId,
                    principalTable: "Stores",
                    principalColumn: "StoreId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Reservations",
            columns: table => new
            {
                ReservationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ListingId = table.Column<int>(type: "int", nullable: false),
                BuyerId = table.Column<int>(type: "int", nullable: false),
                QuantityReserved = table.Column<int>(type: "int", nullable: false),
                TotalAmount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                PickUpCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                PickUpFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                PickUpBy = table.Column<DateTime>(type: "datetime2", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                RecipientName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                RecipientPhone = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                RecipientEmail = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reservations", x => x.ReservationId);
                table.ForeignKey(
                    name: "FK_Reservations_Buyers_BuyerId",
                    column: x => x.BuyerId,
                    principalTable: "Buyers",
                    principalColumn: "BuyerId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reservations_FoodListings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "FoodListings",
                    principalColumn: "ListingId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Buyers_Email",
            table: "Buyers",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FoodListings_StoreId",
            table: "FoodListings",
            column: "StoreId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_BuyerId",
            table: "Reservations",
            column: "BuyerId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_ListingId",
            table: "Reservations",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Stores_Email",
            table: "Stores",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Reservations");

        migrationBuilder.DropTable(
            name: "Buyers");

        migrationBuilder.DropTable(
            name: "FoodListings");

        migrationBuilder.DropTable(
            name: "Stores");
    }
}
