using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PurchaseRequests.Api.Requests.Migrations;

[DbContext(typeof(RequestDbContext))]
[Migration("20261215133000_BudgetOnlyApproval")]
public sealed class BudgetOnlyApproval : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ApprovalLimit", table: "quote_financial_checks");
        migrationBuilder.DropTable(name: "approval_limits");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "ApprovalLimit", table: "quote_financial_checks", type: "numeric(18,2)",
            precision: 18, scale: 2, nullable: false, defaultValue: 0m);
        migrationBuilder.CreateTable(
            name: "approval_limits",
            columns: table => new
            {
                ApproverId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                MaximumAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_approval_limits", x => x.ApproverId));
    }
}
