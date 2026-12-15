using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PurchaseRequests.Api.Requests.Migrations
{
    /// <inheritdoc />
    public partial class MoreSampleSuppliers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "suppliers",
                columns: new[] { "Id", "CategoryCode", "Code", "ContactEmail", "Name" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-0000-0000-000000000024"), "STATIONERY", "STA-NOTEWORTHY", "sales@noteworthy.example", "Noteworthy Paper Goods" },
                    { new Guid("5eed0000-0000-0000-0000-000000000025"), "FURNITURE", "FUR-DESKCRAFT", "sales@deskcraft.example", "DeskCraft Workspace" },
                    { new Guid("5eed0000-0000-0000-0000-000000000026"), "FURNITURE", "FUR-ERGOHOME", "orders@ergohome.example", "ErgoHome Office" },
                    { new Guid("5eed0000-0000-0000-0000-000000000027"), "COMPUTER", "COM-CIRCUITLANE", "sales@circuitlane.example", "Circuit Lane Trading" },
                    { new Guid("5eed0000-0000-0000-0000-000000000028"), "PRINTING", "PRT-INKSPOT", "orders@inkspot.example", "InkSpot Printing Supplies" },
                    { new Guid("5eed0000-0000-0000-0000-000000000029"), "PRINTING", "PRT-PAPERJET", "sales@paperjet.example", "PaperJet Distribution" },
                    { new Guid("5eed0000-0000-0000-0000-000000000030"), "PANTRY", "PAN-FRESHBREW", "orders@freshbrew.example", "Fresh Brew Supplies" },
                    { new Guid("5eed0000-0000-0000-0000-000000000031"), "PANTRY", "PAN-SPARKLE", "sales@sparkle.example", "Sparkle Cleaning Products" },
                    { new Guid("5eed0000-0000-0000-0000-000000000032"), "EQUIPMENT", "EQP-SHREDWELL", "sales@shredwell.example", "Shredwell Machines" },
                    { new Guid("5eed0000-0000-0000-0000-000000000033"), "EQUIPMENT", "EQP-COPYCORE", "orders@copycore.example", "CopyCore Equipment" },
                    { new Guid("5eed0000-0000-0000-0000-000000000034"), "OTHER", "OTH-ALLROUND", "sales@allround.example", "All Round Sourcing" },
                    { new Guid("5eed0000-0000-0000-0000-000000000035"), "OTHER", "OTH-MARKETLINK", "orders@marketlink.example", "MarketLink Supplies" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000024"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000025"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000026"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000027"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000028"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000029"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000030"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000031"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000032"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000033"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000034"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000035"));
        }
    }
}
