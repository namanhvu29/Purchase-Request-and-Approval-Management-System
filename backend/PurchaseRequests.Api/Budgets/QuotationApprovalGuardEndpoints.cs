using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Data;
using PurchaseRequests.Api.Entities;

namespace PurchaseRequests.Api.Budgets;

public sealed record ConfirmQuotationBudgetRequest(
    string? Note
);

public sealed record ApproveQuotationRequest(
    string? RoleCode,
    string? Note
);

public static class QuotationApprovalGuardEndpoints
{
    // [Giả định] Các giá trị trạng thái báo giá & kết quả phê duyệt cần đồng bộ với luồng Quotations.cs
    private const string ApprovedStatus = "Approved";
    private const string QuotationStepType = "QUOTATION_APPROVAL";
    private const string DecisionApproved = "Approved";

    public static void MapQuotationApprovalGuardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/quotations").RequireAuthorization();

        // Kế toán xác nhận ngân sách cho báo giá
        group.MapPost("/{id:long}/budget-confirmations", async (
            long id,
            ConfirmQuotationBudgetRequest? body,
            ClaimsPrincipal user,
            BudgetAndLimitCheckService checker,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var quotation = await db.Quotations
                .Include(q => q.RequestRevision)
                    .ThenInclude(r => r.Request)
                .FirstOrDefaultAsync(q => q.Id == id, ct);

            if (quotation is null)
                return Results.NotFound(new { message = $"Quotation #{id} not found." });

            var actorId = await ResolveActorIdAsync(user, db, ct);
            if (!actorId.HasValue)
                return Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Không xác định được người dùng thực hiện xác nhận ngân sách.");

            var check = await checker.CheckAsync(id, null, null, ct);

            var budget = await db.Budgets
                .FirstOrDefaultAsync(b => b.DepartmentId == check.DepartmentId && b.BudgetMonth == check.BudgetMonth, ct);

            if (budget is null)
            {
                return Results.UnprocessableEntity(new
                {
                    message = $"Không thể xác nhận ngân sách: chưa có ngân sách tháng {check.BudgetMonth:yyyy-MM} cho phòng ban #{check.DepartmentId}.",
                    check
                });
            }

            // [Giả định] Result lưu "Sufficient" khi đủ ngân sách khả dụng, "Insufficient" khi không đủ
            var resultText = check.IsBudgetSufficient ? "Sufficient" : "Insufficient";

            var confirmation = new BudgetConfirmation
            {
                BudgetId = budget.Id,
                QuotationId = quotation.Id,
                ConfirmedBy = actorId.Value,
                CheckedAmount = quotation.TotalAmount,
                AvailableAmount = check.AvailableBudgetAmount,
                Result = resultText,
                ConfirmedAt = DateTime.UtcNow
            };

            db.BudgetConfirmations.Add(confirmation);
            await db.SaveChangesAsync(ct);

            await WriteAuditLogAsync(
                db,
                actorId.Value,
                entityType: nameof(BudgetConfirmation),
                entityId: confirmation.Id,
                action: "BUDGET_CONFIRMED",
                oldValues: null,
                newValues: new
                {
                    confirmation.Id,
                    confirmation.QuotationId,
                    confirmation.BudgetId,
                    confirmation.CheckedAmount,
                    confirmation.AvailableAmount,
                    confirmation.Result,
                    confirmation.ConfirmedAt,
                    body?.Note
                },
                ct: ct);

            return Results.Ok(new
            {
                confirmation.Id,
                confirmation.QuotationId,
                confirmation.BudgetId,
                confirmation.ConfirmedBy,
                confirmation.CheckedAmount,
                confirmation.AvailableAmount,
                confirmation.Result,
                confirmation.ConfirmedAt,
                IsBudgetSufficient = check.IsBudgetSufficient,
                Reasons = check.Reasons
            });
        }).RequireAuthorization(Policies.FinanceOfficer);

        // Chặn hoặc thực hiện duyệt báo giá sau khi kiểm tra ngân sách + xác nhận kế toán + hạn mức
        group.MapPost("/{id:long}/approve", async (
            long id,
            ApproveQuotationRequest? body,
            ClaimsPrincipal user,
            BudgetAndLimitCheckService checker,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var quotation = await db.Quotations.FirstOrDefaultAsync(q => q.Id == id, ct);
            if (quotation is null)
                return Results.NotFound(new { message = $"Quotation #{id} not found." });

            var actorId = await ResolveActorIdAsync(user, db, ct);
            if (!actorId.HasValue)
                return Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Không xác định được người phê duyệt.");

            // [Giả định] Lấy roleCode từ body nếu truyền, fallback sang claim role (chuẩn hóa Approver -> APPROVER)
            var effectiveRoleCode = NormalizeRoleCode(body?.RoleCode ?? user.FindFirstValue(ClaimTypes.Role));
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var check = await checker.CheckAsync(id, effectiveRoleCode, today, ct);

            if (!check.CanApprove)
            {
                await WriteAuditLogAsync(
                    db,
                    actorId.Value,
                    entityType: nameof(Quotation),
                    entityId: quotation.Id,
                    action: "QUOTATION_APPROVAL_BLOCKED",
                    oldValues: new { quotation.Status, quotation.TotalAmount },
                    newValues: new { check.Reasons, effectiveRoleCode },
                    ct: ct);

                return Results.UnprocessableEntity(new
                {
                    message = "Báo giá không đủ điều kiện phê duyệt.",
                    reasons = check.Reasons,
                    check
                });
            }

            var oldStatus = quotation.Status;
            quotation.Status = ApprovedStatus;

            var step = new ApprovalStep
            {
                StepType = QuotationStepType,
                RequestRevisionId = quotation.RequestRevisionId,
                QuotationId = quotation.Id,
                Decision = DecisionApproved,
                DecidedBy = actorId.Value,
                Note = body?.Note,
                DecidedAt = DateTime.UtcNow
            };

            db.ApprovalSteps.Add(step);
            await db.SaveChangesAsync(ct);

            await WriteAuditLogAsync(
                db,
                actorId.Value,
                entityType: nameof(Quotation),
                entityId: quotation.Id,
                action: "QUOTATION_APPROVED",
                oldValues: new { Status = oldStatus, quotation.TotalAmount },
                newValues: new { Status = quotation.Status, quotation.TotalAmount, ApprovalStepId = step.Id },
                ct: ct);

            return Results.Ok(new
            {
                quotation.Id,
                quotation.Status,
                quotation.TotalAmount,
                ApprovalStepId = step.Id,
                BudgetMonth = check.BudgetMonth,
                AvailableBudgetAmount = check.AvailableBudgetAmount,
                ApprovalLimitAmount = check.ApprovalLimitAmount
            });
        }).RequireAuthorization(Policies.Approver);
    }

    private static string? NormalizeRoleCode(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        return role.Trim() switch
        {
            Roles.Approver => "APPROVER",
            Roles.FinanceOfficer => "FINANCE",
            Roles.ProcurementOfficer => "BUYER",
            Roles.Requester => "REQUESTER",
            Roles.Administrator => "ADMIN",
            _ => role.Trim().ToUpperInvariant()
        };
    }

    private static async Task<long?> ResolveActorIdAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken ct)
    {
        var identifier = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(identifier))
            return null;

        if (long.TryParse(identifier, out var id))
            return id;

        return await db.AppUsers
            .Where(u => u.Email == identifier)
            .Select(u => (long?)u.Id)
            .FirstOrDefaultAsync(ct);
    }

    private static async Task WriteAuditLogAsync(
        AppDbContext db,
        long actorId,
        string entityType,
        long entityId,
        string action,
        object? oldValues,
        object? newValues,
        CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues),
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
    }
}
