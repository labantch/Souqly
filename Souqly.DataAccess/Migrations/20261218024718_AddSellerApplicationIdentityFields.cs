using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Souqly.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSellerApplicationIdentityFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Location",
                table: "SellerApplications",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalId",
                table: "SellerApplications",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NationalIdBackPath",
                table: "SellerApplications",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NationalIdFrontPath",
                table: "SellerApplications",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Location", table: "SellerApplications");
            migrationBuilder.DropColumn(name: "NationalId", table: "SellerApplications");
            migrationBuilder.DropColumn(name: "NationalIdBackPath", table: "SellerApplications");
            migrationBuilder.DropColumn(name: "NationalIdFrontPath", table: "SellerApplications");
        }
    }
}
