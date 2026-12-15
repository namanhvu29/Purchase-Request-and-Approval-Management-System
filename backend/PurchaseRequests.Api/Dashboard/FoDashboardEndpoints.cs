using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Data;

namespace PurchaseRequests.Api.Dashboard;

public static class FoDashboardEndpoints
{
    public static void MapFoDashboardEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/dashboard/fo")
            .RequireAuthorization();

        group.MapGet("/summary", GetSummaryAsync);
    }

    private static async Task<IResult> GetSummaryAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        AppDbContext db,
        CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveTo = toDate ?? today;
        var effectiveFrom = fromDate ?? new DateOnly(effectiveTo.Year, effectiveTo.Month, 1);

        if (effectiveFrom > effectiveTo)
        {
            return Results.Problem(
                statusCode: 400,
                title: "fromDate must be earlier than or equal to toDate.");
        }

        var fromUtc = DateTime.SpecifyKind(effectiveFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(effectiveTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        // 1. Đề xuất & biểu đồ theo trạng thái
        // [Giả định] Lấy ngày đề xuất theo RequestRevision.SubmittedAt gần nhất (fallback Request.Id nếu chưa nộp)
        var requestsInRange = await db.Requests
            .AsNoTracking()
            .Where(r => r.Revisions.Any(rev => rev.SubmittedAt.HasValue && rev.SubmittedAt.Value >= fromUtc && rev.SubmittedAt.Value < toExclusiveUtc))
            .Select(r => new { r.Id, r.CurrentStatus })
            .ToListAsync(ct);

        var requestsByStatus = requestsInRange
            .GroupBy(r => string.IsNullOrWhiteSpace(r.CurrentStatus) ? "Unknown" : r.CurrentStatus)
            .Select(g => new
            {
                status = g.Key,
                count = g.Count()
            })
            .OrderByDescending(x => x.count)
            .ToList();

        // 2. Đơn mua hàng (PO), KPI giao thiếu/đủ, biểu đồ giá trị đặt hàng theo ngày
        var ordersInRange = await db.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Lines)
            .Where(po => po.OrderedAt >= fromUtc && po.OrderedAt < toExclusiveUtc)
            .ToListAsync(ct);

        var totalOrderAmount = ordersInRange.Sum(po => po.Lines.Sum(l => l.Quantity * l.UnitPrice));

        var partiallyReceivedCount = await db.PurchaseOrders
            .AsNoTracking()
            .CountAsync(po => po.OrderedAt >= fromUtc && po.OrderedAt < toExclusiveUtc && po.Status == "PartiallyReceived", ct);

        var fullyReceivedCount = await db.PurchaseOrders
            .AsNoTracking()
            .CountAsync(po => po.OrderedAt >= fromUtc && po.OrderedAt < toExclusiveUtc && po.Status == "Received", ct);

        var orderAmountByDate = ordersInRange
            .GroupBy(po => DateOnly.FromDateTime(DateTime.SpecifyKind(po.OrderedAt, DateTimeKind.Utc)))
            .Select(g => new
            {
                date = g.Key.ToString("yyyy-MM-dd"),
                amount = g.Sum(po => po.Lines.Sum(l => l.Quantity * l.UnitPrice)),
                orderCount = g.Count()
            })
            .OrderBy(x => x.date)
            .ToList();

        // 3. Bảng tổng hợp theo danh mục
        var orderLinesWithCategory = await db.OrderLines
            .AsNoTracking()
            .Include(ol => ol.PurchaseOrder)
            .Include(ol => ol.QuotationLine)
                .ThenInclude(ql => ql.RequestLine)
                    .ThenInclude(rl => rl.Category)
            .Where(ol => ol.PurchaseOrder.OrderedAt >= fromUtc && ol.PurchaseOrder.OrderedAt < toExclusiveUtc)
            .ToListAsync(ct);

        var categorySummary = orderLinesWithCategory
            .GroupBy(ol => new
            {
                CategoryId = ol.QuotationLine.RequestLine.CategoryId,
                CategoryName = ol.QuotationLine.RequestLine.Category?.Name ?? "Chưa phân loại"
            })
            .Select(g => new
            {
                categoryId = g.Key.CategoryId,
                categoryName = g.Key.CategoryName,
                orderCount = g.Select(x => x.PurchaseOrderId).Distinct().Count(),
                quantity = g.Sum(x => x.Quantity),
                amount = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .OrderByDescending(x => x.amount)
            .ToList();

        return Results.Ok(new
        {
            filter = new
            {
                fromDate = effectiveFrom.ToString("yyyy-MM-dd"),
                toDate = effectiveTo.ToString("yyyy-MM-dd")
            },
            kpis = new
            {
                requestCount = requestsInRange.Count,
                totalOrderAmount,
                partiallyReceivedOrderCount = partiallyReceivedCount,
                fullyReceivedOrderCount = fullyReceivedCount
            },
            charts = new
            {
                orderAmountByDate,
                requestsByStatus
            },
            categorySummary
        });
    }
}
