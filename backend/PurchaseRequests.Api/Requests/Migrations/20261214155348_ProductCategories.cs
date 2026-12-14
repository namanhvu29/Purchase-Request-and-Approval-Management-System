using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PurchaseRequests.Api.Requests.Migrations
{
    /// <inheritdoc />
    public partial class ProductCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CategoryCode",
                table: "suppliers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                // Nhà cung cấp có sẵn trước migration này chưa có danh mục: xếp vào Other.
                defaultValue: "OTHER");

            migrationBuilder.AddColumn<int>(
                name: "CatalogItemId",
                table: "request_lines",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CategoryCode",
                table: "purchase_requests",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "product_categories",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_categories", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "catalog_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    CategoryCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_catalog_items_product_categories_CategoryCode",
                        column: x => x.CategoryCode,
                        principalTable: "product_categories",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "product_categories",
                columns: new[] { "Code", "Name", "SortOrder" },
                values: new object[,]
                {
                    { "COMPUTER", "Computer Accessories", 3 },
                    { "EQUIPMENT", "Office Equipment", 6 },
                    { "FURNITURE", "Office Furniture", 2 },
                    { "OTHER", "Other", 99 },
                    { "PANTRY", "Pantry & Cleaning", 5 },
                    { "PRINTING", "Printing Supplies", 4 },
                    { "STATIONERY", "Stationery", 1 }
                });

            migrationBuilder.InsertData(
                table: "catalog_items",
                columns: new[] { "Id", "CategoryCode", "Name" },
                values: new object[,]
                {
                    { 1, "STATIONERY", "A4 paper" },
                    { 2, "STATIONERY", "Notebook" },
                    { 3, "STATIONERY", "Ballpoint pen" },
                    { 4, "STATIONERY", "Pencil" },
                    { 5, "STATIONERY", "Highlighter" },
                    { 6, "STATIONERY", "Stapler" },
                    { 7, "STATIONERY", "Staples" },
                    { 8, "STATIONERY", "Paper clips" },
                    { 9, "STATIONERY", "Sticky notes" },
                    { 10, "STATIONERY", "File folder" },
                    { 11, "STATIONERY", "Scissors" },
                    { 12, "STATIONERY", "Tape" },
                    { 13, "FURNITURE", "Office desk" },
                    { 14, "FURNITURE", "Office chair" },
                    { 15, "FURNITURE", "Meeting table" },
                    { 16, "FURNITURE", "Filing cabinet" },
                    { 17, "FURNITURE", "Bookshelf" },
                    { 18, "FURNITURE", "Drawer unit" },
                    { 19, "FURNITURE", "Whiteboard" },
                    { 20, "COMPUTER", "Keyboard" },
                    { 21, "COMPUTER", "Mouse" },
                    { 22, "COMPUTER", "USB flash drive" },
                    { 23, "COMPUTER", "Headset" },
                    { 24, "COMPUTER", "Webcam" },
                    { 25, "COMPUTER", "Monitor" },
                    { 26, "COMPUTER", "HDMI cable" },
                    { 27, "COMPUTER", "External hard drive" },
                    { 28, "COMPUTER", "Laptop charger" },
                    { 29, "PRINTING", "Ink cartridge" },
                    { 30, "PRINTING", "Toner" },
                    { 31, "PRINTING", "Label paper" },
                    { 32, "PRINTING", "Laminating pouch" },
                    { 33, "PRINTING", "Photo paper" },
                    { 34, "PANTRY", "Drinking water" },
                    { 35, "PANTRY", "Coffee" },
                    { 36, "PANTRY", "Tea" },
                    { 37, "PANTRY", "Paper cups" },
                    { 38, "PANTRY", "Tissues" },
                    { 39, "PANTRY", "Hand soap" },
                    { 40, "PANTRY", "Trash bags" },
                    { 41, "PANTRY", "Detergent" },
                    { 42, "EQUIPMENT", "Printer" },
                    { 43, "EQUIPMENT", "Scanner" },
                    { 44, "EQUIPMENT", "Projector" },
                    { 45, "EQUIPMENT", "Paper shredder" },
                    { 46, "EQUIPMENT", "Calculator" },
                    { 47, "EQUIPMENT", "Desk phone" },
                    { 48, "EQUIPMENT", "Extension cord" }
                });

            migrationBuilder.InsertData(
                table: "suppliers",
                columns: new[] { "Id", "CategoryCode", "Code", "ContactEmail", "Name" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-0000-0000-000000000001"), "STATIONERY", "STA-PAPERLINE", "sales@paperline.example", "Paperline Stationery" },
                    { new Guid("5eed0000-0000-0000-0000-000000000002"), "STATIONERY", "STA-INKWELL", "orders@inkwell.example", "Inkwell Pens & Paper" },
                    { new Guid("5eed0000-0000-0000-0000-000000000003"), "STATIONERY", "STA-CLIPSTAPLE", "hello@clipstaple.example", "Clip & Staple Co." },
                    { new Guid("5eed0000-0000-0000-0000-000000000004"), "STATIONERY", "STA-BLUEBIRD", "sales@bluebird.example", "Bluebird Office Supplies" },
                    { new Guid("5eed0000-0000-0000-0000-000000000005"), "FURNITURE", "FUR-OAKLINE", "sales@oakline.example", "Oakline Furniture" },
                    { new Guid("5eed0000-0000-0000-0000-000000000006"), "FURNITURE", "FUR-COMFORT", "orders@comfortseating.example", "Comfort Seating Co." },
                    { new Guid("5eed0000-0000-0000-0000-000000000007"), "FURNITURE", "FUR-VIETWOOD", "contact@vietwood.example", "Viet Wood Interiors" },
                    { new Guid("5eed0000-0000-0000-0000-000000000008"), "COMPUTER", "COM-BYTEHUB", "sales@bytehub.example", "ByteHub Electronics" },
                    { new Guid("5eed0000-0000-0000-0000-000000000009"), "COMPUTER", "COM-NOVATECH", "orders@novatech.example", "Nova Tech Supply" },
                    { new Guid("5eed0000-0000-0000-0000-000000000010"), "COMPUTER", "COM-PIXEL", "hello@pixelperipherals.example", "Pixel Peripherals" },
                    { new Guid("5eed0000-0000-0000-0000-000000000011"), "COMPUTER", "COM-LINKPORT", "sales@linkport.example", "LinkPort Accessories" },
                    { new Guid("5eed0000-0000-0000-0000-000000000012"), "PRINTING", "PRT-PRINTPRO", "sales@printpro.example", "PrintPro Supplies" },
                    { new Guid("5eed0000-0000-0000-0000-000000000013"), "PRINTING", "PRT-TONERMAX", "orders@tonermax.example", "TonerMax Trading" },
                    { new Guid("5eed0000-0000-0000-0000-000000000014"), "PRINTING", "PRT-LABELWORKS", "contact@labelworks.example", "LabelWorks" },
                    { new Guid("5eed0000-0000-0000-0000-000000000015"), "PANTRY", "PAN-GREENLEAF", "sales@greenleaf.example", "Green Leaf Pantry" },
                    { new Guid("5eed0000-0000-0000-0000-000000000016"), "PANTRY", "PAN-CLEANCO", "orders@cleanco.example", "CleanCo Services" },
                    { new Guid("5eed0000-0000-0000-0000-000000000017"), "PANTRY", "PAN-DAILYMART", "sales@dailymart.example", "Daily Mart Wholesale" },
                    { new Guid("5eed0000-0000-0000-0000-000000000018"), "EQUIPMENT", "EQP-OFFICETECH", "sales@officetech.example", "OfficeTech Solutions" },
                    { new Guid("5eed0000-0000-0000-0000-000000000019"), "EQUIPMENT", "EQP-BRIGHT", "orders@brightoffice.example", "Bright Office Equipment" },
                    { new Guid("5eed0000-0000-0000-0000-000000000020"), "EQUIPMENT", "EQP-PROJECTVIEW", "contact@projectview.example", "ProjectView Systems" },
                    { new Guid("5eed0000-0000-0000-0000-000000000021"), "OTHER", "OTH-GENERAL", "sales@generaltrading.example", "General Trading House" },
                    { new Guid("5eed0000-0000-0000-0000-000000000022"), "OTHER", "OTH-EVERYDAY", "orders@everydaysupplies.example", "Everyday Supplies Co." },
                    { new Guid("5eed0000-0000-0000-0000-000000000023"), "OTHER", "OTH-ONESTOP", "contact@onestop.example", "One Stop Procurement" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_CategoryCode",
                table: "suppliers",
                column: "CategoryCode");

            migrationBuilder.CreateIndex(
                name: "IX_request_lines_CatalogItemId",
                table: "request_lines",
                column: "CatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requests_CategoryCode",
                table: "purchase_requests",
                column: "CategoryCode");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_items_CategoryCode_Name",
                table: "catalog_items",
                columns: new[] { "CategoryCode", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_purchase_requests_product_categories_CategoryCode",
                table: "purchase_requests",
                column: "CategoryCode",
                principalTable: "product_categories",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_request_lines_catalog_items_CatalogItemId",
                table: "request_lines",
                column: "CatalogItemId",
                principalTable: "catalog_items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_suppliers_product_categories_CategoryCode",
                table: "suppliers",
                column: "CategoryCode",
                principalTable: "product_categories",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_purchase_requests_product_categories_CategoryCode",
                table: "purchase_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_request_lines_catalog_items_CatalogItemId",
                table: "request_lines");

            migrationBuilder.DropForeignKey(
                name: "FK_suppliers_product_categories_CategoryCode",
                table: "suppliers");

            migrationBuilder.DropTable(
                name: "catalog_items");

            migrationBuilder.DropTable(
                name: "product_categories");

            migrationBuilder.DropIndex(
                name: "IX_suppliers_CategoryCode",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "IX_request_lines_CatalogItemId",
                table: "request_lines");

            migrationBuilder.DropIndex(
                name: "IX_purchase_requests_CategoryCode",
                table: "purchase_requests");

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000006"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000007"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000008"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000009"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000010"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000011"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000012"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000013"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000014"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000015"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000016"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000017"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000018"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000019"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000020"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000021"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000022"));

            migrationBuilder.DeleteData(
                table: "suppliers",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-0000-0000-000000000023"));

            migrationBuilder.DropColumn(
                name: "CategoryCode",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "CatalogItemId",
                table: "request_lines");

            migrationBuilder.DropColumn(
                name: "CategoryCode",
                table: "purchase_requests");
        }
    }
}
