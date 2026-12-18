using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Souqly.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddParentOrderContactAndShipping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactName",
                table: "ParentOrders",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "ParentOrders",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ShippingAddress",
                table: "ParentOrders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactName",
                table: "ParentOrders");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "ParentOrders");

            migrationBuilder.DropColumn(
                name: "ShippingAddress",
                table: "ParentOrders");
        }
    }
}
