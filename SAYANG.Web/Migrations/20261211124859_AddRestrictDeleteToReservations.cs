using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAYANG.Web.Migrations;

/// <inheritdoc />
public partial class _20261211124859_AddRestrictDeleteToReservations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reservations_FoodListings_ListingId",
            table: "Reservations");

        migrationBuilder.AddForeignKey(
            name: "FK_Reservations_FoodListings_ListingId",
            table: "Reservations",
            column: "ListingId",
            principalTable: "FoodListings",
            principalColumn: "ListingId",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reservations_FoodListings_ListingId",
            table: "Reservations");

        migrationBuilder.AddForeignKey(
            name: "FK_Reservations_FoodListings_ListingId",
            table: "Reservations",
            column: "ListingId",
            principalTable: "FoodListings",
            principalColumn: "ListingId",
            onDelete: ReferentialAction.Restrict);
    }
}
