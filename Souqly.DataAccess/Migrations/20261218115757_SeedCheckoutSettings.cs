using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Souqly.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SeedCheckoutSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "SystemSettings",
                columns: new[] { "Id", "Description", "Key", "UpdatedAt", "UpdatedByUserId", "Value" },
                values: new object[,]
                {
                    { 8, "Delivery fee in EGP charged per seller/workshop in an order.", "Checkout.DeliveryFeePerSeller", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "50" },
                    { 9, "Souqly commission rate on each seller order (0.10 = 10%).", "Checkout.CommissionRate", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "0.10" },
                    { 10, "Online deposit share required for cash-on-delivery orders (0.20 = 20%).", "Checkout.CodDepositRate", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "0.20" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SystemSettings",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "SystemSettings",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "SystemSettings",
                keyColumn: "Id",
                keyValue: 10);
        }
    }
}
