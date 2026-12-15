using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PurchaseRequests.Api.Requests.Migrations;

[DbContext(typeof(RequestDbContext))]
[Migration("20261215140000_AccountLocking")]
public sealed class AccountLocking : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<bool>(
            name: "IsLocked", table: "app_users", type: "boolean", nullable: false, defaultValue: false);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "IsLocked", table: "app_users");
}
