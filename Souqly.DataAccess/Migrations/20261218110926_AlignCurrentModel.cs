using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Souqly.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AlignCurrentModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HubReceipts_AspNetUsers_CheckedByUserId",
                table: "HubReceipts");

            migrationBuilder.DropForeignKey(
                name: "FK_HubReceipts_AspNetUsers_DecidedByAdminId",
                table: "HubReceipts");

            migrationBuilder.DropForeignKey(
                name: "FK_HubReceipts_AspNetUsers_ReceivedByUserId",
                table: "HubReceipts");

            migrationBuilder.AddForeignKey(
                name: "FK_HubReceipts_AspNetUsers_CheckedByUserId",
                table: "HubReceipts",
                column: "CheckedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_HubReceipts_AspNetUsers_DecidedByAdminId",
                table: "HubReceipts",
                column: "DecidedByAdminId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_HubReceipts_AspNetUsers_ReceivedByUserId",
                table: "HubReceipts",
                column: "ReceivedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HubReceipts_AspNetUsers_CheckedByUserId",
                table: "HubReceipts");

            migrationBuilder.DropForeignKey(
                name: "FK_HubReceipts_AspNetUsers_DecidedByAdminId",
                table: "HubReceipts");

            migrationBuilder.DropForeignKey(
                name: "FK_HubReceipts_AspNetUsers_ReceivedByUserId",
                table: "HubReceipts");

            migrationBuilder.AddForeignKey(
                name: "FK_HubReceipts_AspNetUsers_CheckedByUserId",
                table: "HubReceipts",
                column: "CheckedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HubReceipts_AspNetUsers_DecidedByAdminId",
                table: "HubReceipts",
                column: "DecidedByAdminId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HubReceipts_AspNetUsers_ReceivedByUserId",
                table: "HubReceipts",
                column: "ReceivedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
