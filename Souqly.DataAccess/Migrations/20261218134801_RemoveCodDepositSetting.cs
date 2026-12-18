using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Souqly.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCodDepositSetting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SystemSettings",
                keyColumn: "Id",
                keyValue: 10);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "SystemSettings",
                columns: new[] { "Id", "Description", "Key", "UpdatedAt", "UpdatedByUserId", "Value" },
                values: new object[] { 10, "Online deposit share required for cash-on-delivery orders (0.20 = 20%).", "Checkout.CodDepositRate", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "0.20" });
        }
    }
}
