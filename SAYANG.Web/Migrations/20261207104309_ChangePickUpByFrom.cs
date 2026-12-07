using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAYANG.Web.Migrations;

/// <inheritdoc />
public partial class _20261207104309_ChangePickUpByFrom : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<TimeOnly>(
            name: "PickUpFrom",
            table: "FoodListings",
            type: "time",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime2");

        migrationBuilder.AlterColumn<TimeOnly>(
            name: "PickUpBy",
            table: "FoodListings",
            type: "time",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime2");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<DateTime>(
            name: "PickUpFrom",
            table: "FoodListings",
            type: "datetime2",
            nullable: false,
            oldClrType: typeof(TimeOnly),
            oldType: "time");

        migrationBuilder.AlterColumn<DateTime>(
            name: "PickUpBy",
            table: "FoodListings",
            type: "datetime2",
            nullable: false,
            oldClrType: typeof(TimeOnly),
            oldType: "time");
    }
}
