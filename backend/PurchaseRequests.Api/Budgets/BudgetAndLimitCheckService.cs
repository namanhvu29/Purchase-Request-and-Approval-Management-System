using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Data;
using PurchaseRequests.Api.Entities;

namespace PurchaseRequests.Api.Budgets;

public sealed record BudgetLimitCheckResult(
    long QuotationId,
    long DepartmentId,
    DateOnly BudgetMonth,
    string Currency,
    decimal QuotationAmount,
    decimal? MonthlyBudgetAmount,
    decimal AvailableBudgetAmount,
    bool HasBudgetRecord,
    bool IsBudgetSufficient,
    string? ApproverRole,
    decimal? ApprovalLimitAmount,
    bool HasActiveApprovalLimit,
    bool IsWithinApprovalLimit,
    bool CanApprove,
    IReadOnlyList<string> Reasons
);

public sealed class BudgetAndLimitCheckService(AppDbContext db)
{
    // [Giả định] ApprovedStatuses và ConfirmedStatuses cần khớp với quy ước trạng thái thực tế của nhóm
    private static readonly string[] ApprovedQuotationStatuses = ["Approved", "APPROVED"];
    private static readonly string[] ConfirmedBudgetStatuses = ["Sufficient", "CONFIRMED", "Approved"];

    public async Task<BudgetLimitCheckResult> CheckAsync(
        long quotationId,
        string? approverRole = null,
        DateOnly? referenceDate = null,
        CancellationToken ct = default)
    {
        var checkDate = referenceDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var reasons = new List<string>();

        var quotation = await db.Set<Quotation>()
            .Include(q => q.RequestRevision)
                .ThenInclude(r => r.Request)
            .FirstOrDefaultAsync(q => q.Id == quotationId, ct)
            ?? throw new KeyNotFoundException($"Quotation #{quotationId} not found.");

        var request = quotation.RequestRevision.Request;
        var departmentId = request.DepartmentId;

        // [Giả định] Lấy tháng ngân sách từ ngày tạo/gửi đề xuất nếu có, fallback về ngày hiện tại (chuẩn hóa mùng 1)
        var sourceDate = quotation.RequestRevision.SubmittedAt.HasValue
            ? DateOnly.FromDateTime(quotation.RequestRevision.SubmittedAt.Value)
            : checkDate;
        var budgetMonth = new DateOnly(sourceDate.Year, sourceDate.Month, 1);

        var budget = await db.Set<Budget>()
            .FirstOrDefaultAsync(b => b.DepartmentId == departmentId && b.BudgetMonth == budgetMonth, ct);

        var hasBudgetRecord = budget is not null;
        decimal? monthlyBudgetAmount = budget?.Amount;
        var currency = budget?.Currency ?? quotation.Currency;

        // [Giả định] Khoản đã dùng trong tháng tính từ các báo giá đã duyệt của cùng phòng ban trong tháng
        // (hoặc các xác nhận ngân sách hợp lệ của báo giá khác); loại trừ chính báo giá đang kiểm tra
        var committedAmount = await db.Set<Quotation>()
            .Include(q => q.RequestRevision)
                .ThenInclude(r => r.Request)
            .Where(q => q.Id != quotation.Id
                && q.RequestRevision.Request.DepartmentId == departmentId
                && ApprovedQuotationStatuses.Contains(q.Status))
            .SumAsync(q => (decimal?)q.TotalAmount, ct) ?? 0m;

        var availableAmount = hasBudgetRecord
            ? monthlyBudgetAmount!.Value - committedAmount
            : 0m;

        var isBudgetSufficient = hasBudgetRecord && quotation.TotalAmount <= availableAmount;
        if (!hasBudgetRecord)
            reasons.Add($"Chưa cấu hình ngân sách tháng {budgetMonth:yyyy-MM} cho phòng ban #{departmentId}.");
        else if (!isBudgetSufficient)
            reasons.Add($"Không đủ ngân sách khả dụng ({availableAmount:N0} {currency} khả dụng so với {quotation.TotalAmount:N0} {quotation.Currency} của báo giá).");

        // Kiểm tra hạn mức phê duyệt theo vai trò (nếu truyền approverRole)
        decimal? approvalLimitAmount = null;
        var hasActiveApprovalLimit = false;
        var isWithinApprovalLimit = true;

        if (!string.IsNullOrWhiteSpace(approverRole))
        {
            // [Giả định] Tên DbSet hạn mức phê duyệt là ApprovalLimits với các cột RoleName/RoleId, MaxAmount, EffectiveFrom, EffectiveTo
            var limit = await db.ApprovalLimits
    .Include(al => al.Role)
    .Where(al => al.Role.Code == approverRole
        && al.EffectiveFrom <= checkDate
        && (al.EffectiveTo == null || al.EffectiveTo >= checkDate))
    .OrderByDescending(al => al.EffectiveFrom)
    .ThenByDescending(al => al.Id)
    .FirstOrDefaultAsync(ct);



            if (limit is null)
            {
                hasActiveApprovalLimit = false;
                isWithinApprovalLimit = false;
                reasons.Add($"Không tìm thấy hạn mức phê duyệt đang hiệu lực cho vai trò '{approverRole}' tại ngày {checkDate:yyyy-MM-dd}.");
            }
            else
            {
                hasActiveApprovalLimit = true;
                approvalLimitAmount = limit.MaxAmount;
                isWithinApprovalLimit = quotation.TotalAmount <= limit.MaxAmount;
                if (!isWithinApprovalLimit)
                    reasons.Add($"Giá trị báo giá ({quotation.TotalAmount:N0} {quotation.Currency}) vượt hạn mức phê duyệt của '{approverRole}' ({limit.MaxAmount:N0} {limit.Currency}).");
            }
        }

        // Kiểm tra xác nhận ngân sách gần nhất của kế toán cho báo giá này
        var latestConfirmation = await db.Set<BudgetConfirmation>()
            .Where(c => c.QuotationId == quotation.Id)
            .OrderByDescending(c => c.ConfirmedAt)
            .ThenByDescending(c => c.Id)
            .FirstOrDefaultAsync(ct);

        var hasValidConfirmation = latestConfirmation is not null
            && ConfirmedBudgetStatuses.Contains(latestConfirmation.Result)
            && latestConfirmation.CheckedAmount == quotation.TotalAmount;

        if (!hasValidConfirmation)
        {
            if (latestConfirmation is null)
                reasons.Add("Báo giá chưa có xác nhận ngân sách từ kế toán.");
            else if (latestConfirmation.CheckedAmount != quotation.TotalAmount)
                reasons.Add("Tổng tiền báo giá đã thay đổi sau lần xác nhận ngân sách gần nhất; cần kế toán xác nhận lại.");
            else
                reasons.Add($"Xác nhận ngân sách gần nhất không đạt ('{latestConfirmation.Result}').");
        }

        var canApprove = isBudgetSufficient && isWithinApprovalLimit && hasValidConfirmation;

        return new BudgetLimitCheckResult(
            QuotationId: quotation.Id,
            DepartmentId: departmentId,
            BudgetMonth: budgetMonth,
            Currency: currency,
            QuotationAmount: quotation.TotalAmount,
            MonthlyBudgetAmount: monthlyBudgetAmount,
            AvailableBudgetAmount: availableAmount,
            HasBudgetRecord: hasBudgetRecord,
            IsBudgetSufficient: isBudgetSufficient,
            ApproverRole: approverRole,
            ApprovalLimitAmount: approvalLimitAmount,
            HasActiveApprovalLimit: hasActiveApprovalLimit,
            IsWithinApprovalLimit: isWithinApprovalLimit,
            CanApprove: canApprove,
            Reasons: reasons
        );
    }
}
