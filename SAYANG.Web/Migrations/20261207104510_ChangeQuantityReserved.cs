using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAYANG.Web.Migrations;

/// <inheritdoc />
public partial class _20261207104510_ChangeQuantityReserved : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "QuantityAvailable",
            table: "FoodListings",
            newName: "QuantityReserved");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "QuantityReserved",
            table: "FoodListings",
            newName: "QuantityAvailable");
    }
}
