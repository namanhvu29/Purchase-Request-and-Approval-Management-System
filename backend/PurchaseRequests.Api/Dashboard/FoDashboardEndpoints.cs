using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Data;

namespace PurchaseRequests.Api.Dashboard;

public static class FoDashboardEndpoints
{
    private static readonly string[] AwaitingDeliveryStatuses = ["Ordered", "PartiallyReceived"];
    private static readonly string[] FullyReceivedStatuses = ["Received", "Closed"];
    private static readonly string[] RejectedOrReturnedTokens = ["Rejected", "Returned"];

    public static void MapFoDashboardEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/dashboard/fo")
            .RequireAuthorization(Policies.FinanceOfficer);

        group.MapGet("/summary", GetSummaryAsync);
        group.MapGet("/details", GetDetailsAsync);
        group.MapGet("/export", ExportAsync);
    }

    private static (DateOnly From, DateOnly To) ResolveDateRange(DateOnly? fromDate, DateOnly? toDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var to = toDate ?? today;
        var from = fromDate ?? new DateOnly(to.Year, to.Month, 1);
        return (from, to);
    }

    private static async Task<IResult> GetSummaryAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        long? categoryId,
        long? supplierId,
        string? status,
        AppDbContext db,
        CancellationToken ct)
    {
        var (effectiveFrom, effectiveTo) = ResolveDateRange(fromDate, toDate);
        if (effectiveFrom > effectiveTo)
        {
            return Results.Problem(
                statusCode: 400,
                title: "fromDate must be earlier than or equal to toDate.");
        }

        var fromUtc = DateTime.SpecifyKind(effectiveFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(effectiveTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        // 1. Đề xuất: đề xuất chưa có báo giá vẫn tính số lượng, giá trị tiền trả null
        var requestRows = await db.Requests
            .AsNoTracking()
            .Include(r => r.Revisions)
                .ThenInclude(rev => rev.Lines)
                    .ThenInclude(l => l.Category)
            .Include(r => r.Revisions)
                .ThenInclude(rev => rev.Quotations)
            .Include(r => r.Revisions)
                .ThenInclude(rev => rev.ApprovalSteps)
            .Where(r => r.Revisions.Any(rev =>
                rev.SubmittedAt.HasValue &&
                rev.SubmittedAt.Value >= fromUtc &&
                rev.SubmittedAt.Value < toExclusiveUtc))
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(status))
        {
            requestRows = requestRows
                .Where(r => string.Equals(r.CurrentStatus, status.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (categoryId.HasValue)
        {
            requestRows = requestRows
                .Where(r => r.Revisions.Any(rev => rev.Lines.Any(l => l.CategoryId == categoryId.Value)))
                .ToList();
        }

        if (supplierId.HasValue)
        {
            requestRows = requestRows
                .Where(r => r.Revisions.Any(rev => rev.Quotations.Any(q => q.SupplierId == supplierId.Value)))
                .ToList();
        }

        var requestCount = requestRows.Count;
        var unquotedRequestCount = requestRows.Count(r => !r.Revisions.Any(rev => rev.Quotations.Count > 0));

        var rejectedOrReturnedCount = requestRows.Count(r =>
            (!string.IsNullOrWhiteSpace(r.CurrentStatus) &&
             RejectedOrReturnedTokens.Any(tok => r.CurrentStatus.Contains(tok, StringComparison.OrdinalIgnoreCase))) ||
            r.Revisions.SelectMany(rev => rev.ApprovalSteps).Any(s =>
                !string.IsNullOrWhiteSpace(s.Decision) &&
                RejectedOrReturnedTokens.Any(tok => s.Decision.Contains(tok, StringComparison.OrdinalIgnoreCase))));

        var hasAnyQuotationInRequests = requestRows
            .SelectMany(r => r.Revisions)
            .SelectMany(rev => rev.Quotations)
            .Any(q => !supplierId.HasValue || q.SupplierId == supplierId.Value);

        decimal? totalQuotedRequestAmount = hasAnyQuotationInRequests
            ? requestRows
                .SelectMany(r => r.Revisions)
                .SelectMany(rev => rev.Quotations)
                .Where(q => !supplierId.HasValue || q.SupplierId == supplierId.Value)
                .Sum(q => q.TotalAmount)
            : null;

        var requestsByStatus = requestRows
            .GroupBy(r => string.IsNullOrWhiteSpace(r.CurrentStatus) ? "Unknown" : r.CurrentStatus)
            .Select(g =>
            {
                var statusQuotations = g.SelectMany(r => r.Revisions)
                    .SelectMany(rev => rev.Quotations)
                    .Where(q => !supplierId.HasValue || q.SupplierId == supplierId.Value)
                    .ToList();

                return new
                {
                    status = g.Key,
                    count = g.Count(),
                    unquotedCount = g.Count(r => !r.Revisions.Any(rev => rev.Quotations.Count > 0)),
                    amount = statusQuotations.Count > 0 ? (decimal?)statusQuotations.Sum(q => q.TotalAmount) : null
                };
            })
            .OrderByDescending(x => x.count)
            .ToList();

        // 2. Đơn mua hàng (PO), trạng thái giao hàng, thuế & phí vận chuyển
        var ordersQuery = db.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Quotation)
            .Include(po => po.Lines)
                .ThenInclude(l => l.ReceiptLines)
            .Include(po => po.Lines)
                .ThenInclude(l => l.QuotationLine)
                    .ThenInclude(ql => ql.RequestLine)
                        .ThenInclude(rl => rl.Category)
            .Where(po => po.OrderedAt >= fromUtc && po.OrderedAt < toExclusiveUtc);

        if (supplierId.HasValue)
            ordersQuery = ordersQuery.Where(po => po.SupplierId == supplierId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            ordersQuery = ordersQuery.Where(po => po.Status == status.Trim());

        var ordersInRange = await ordersQuery.ToListAsync(ct);

        if (categoryId.HasValue)
        {
            ordersInRange = ordersInRange
                .Where(po => po.Lines.Any(l => l.QuotationLine.RequestLine.CategoryId == categoryId.Value))
                .ToList();
        }

        var hasOrders = ordersInRange.Count > 0;
        var allLines = ordersInRange.SelectMany(po => po.Lines).ToList();

        decimal? subtotalOrderAmount = hasOrders
            ? allLines.Sum(l => l.Quantity * l.UnitPrice)
            : null;

        decimal? totalTaxAmount = hasOrders
            ? allLines.Sum(l => l.QuotationLine.TaxAmount * l.Quantity)
            : null;

        decimal? totalShippingFee = hasOrders
            ? ordersInRange.Sum(po => po.Quotation?.ShippingFee ?? 0m)
            : null;

        decimal? totalOrderAmount = hasOrders
            ? (subtotalOrderAmount ?? 0m) + (totalTaxAmount ?? 0m) + (totalShippingFee ?? 0m)
            : null;

        var awaitingDeliveryCount = ordersInRange.Count(po =>
            !string.IsNullOrWhiteSpace(po.Status) &&
            AwaitingDeliveryStatuses.Contains(po.Status, StringComparer.OrdinalIgnoreCase));

        var fullyReceivedCount = ordersInRange.Count(po =>
            !string.IsNullOrWhiteSpace(po.Status) &&
            FullyReceivedStatuses.Contains(po.Status, StringComparer.OrdinalIgnoreCase));

        var missingQuantity = hasOrders
            ? allLines.Sum(l => Math.Max(0, l.Quantity - l.ReceiptLines.Sum(rl => rl.AcceptedQty)))
            : 0;

        var orderAmountByDate = ordersInRange
            .GroupBy(po => DateOnly.FromDateTime(DateTime.SpecifyKind(po.OrderedAt, DateTimeKind.Utc)))
            .Select(g =>
            {
                var daySubtotal = g.Sum(po => po.Lines.Sum(l => l.Quantity * l.UnitPrice));
                var dayTax = g.Sum(po => po.Lines.Sum(l => l.QuotationLine.TaxAmount * l.Quantity));
                var dayShipping = g.Sum(po => po.Quotation?.ShippingFee ?? 0m);
                return new
                {
                    date = g.Key.ToString("yyyy-MM-dd"),
                    subtotalAmount = daySubtotal,
                    taxAmount = dayTax,
                    shippingFee = dayShipping,
                    amount = (decimal?)(daySubtotal + dayTax + dayShipping),
                    orderCount = g.Count()
                };
            })
            .OrderBy(x => x.date)
            .ToList();

        // 3. Bảng tổng hợp theo danh mục: trả đủ mọi danh mục (kể cả chưa có đơn -> giá trị 0)
        var allCategories = await db.Categories
            .AsNoTracking()
            .Where(c => !categoryId.HasValue || c.Id == categoryId.Value)
            .OrderBy(c => c.Id)
            .ToListAsync(ct);

        var allocatedLines = ordersInRange.SelectMany(po =>
        {
            var poSubtotal = po.Lines.Sum(l => l.Quantity * l.UnitPrice);
            var poShipping = po.Quotation?.ShippingFee ?? 0m;
            var isAwaiting = !string.IsNullOrWhiteSpace(po.Status) &&
                             AwaitingDeliveryStatuses.Contains(po.Status, StringComparer.OrdinalIgnoreCase);

            return po.Lines.Select(l =>
            {
                var lineSubtotal = l.Quantity * l.UnitPrice;
                var lineTax = l.QuotationLine.TaxAmount * l.Quantity;
                var allocatedShipping = poSubtotal > 0m
                    ? poShipping * (lineSubtotal / poSubtotal)
                    : (po.Lines.Count > 0 ? poShipping / po.Lines.Count : 0m);

                return new
                {
                    OrderId = po.Id,
                    IsAwaiting = isAwaiting,
                    CategoryId = l.QuotationLine.RequestLine.CategoryId,
                    CategoryCode = ResolveCategoryCode(l.QuotationLine.RequestLine.Category),
                    CategoryName = l.QuotationLine.RequestLine.Category?.Name ?? "Uncategorized",
                    Quantity = l.Quantity,
                    MissingQty = Math.Max(0, l.Quantity - l.ReceiptLines.Sum(rl => rl.AcceptedQty)),
                    Subtotal = lineSubtotal,
                    Tax = lineTax,
                    Shipping = allocatedShipping,
                    GrossAmount = lineSubtotal + lineTax + allocatedShipping
                };
            });
        }).ToList();

        var requestLinesInRange = requestRows
            .SelectMany(r => r.Revisions
                .OrderByDescending(rev => rev.RevisionNo)
                .Take(1)
                .SelectMany(rev => rev.Lines.Select(l => new { RequestId = r.Id, l.CategoryId })))
            .ToList();

        var categorySummary = allCategories.Select(cat =>
        {
            var catLines = allocatedLines.Where(x => x.CategoryId == cat.Id).ToList();
            var reqCountForCat = requestLinesInRange
                .Where(x => x.CategoryId == cat.Id)
                .Select(x => x.RequestId)
                .Distinct()
                .Count();

            var awaitingOrdersForCat = catLines
                .Where(x => x.IsAwaiting)
                .Select(x => x.OrderId)
                .Distinct()
                .Count();

            var orderCountForCat = catLines
                .Select(x => x.OrderId)
                .Distinct()
                .Count();

            return new
            {
                categoryId = cat.Id,
                categoryCode = ResolveCategoryCode(cat),
                categoryName = string.IsNullOrWhiteSpace(cat.Name) ? "Uncategorized" : cat.Name,
                requestCount = reqCountForCat,
                awaitingDeliveryOrderCount = awaitingOrdersForCat,
                orderCount = orderCountForCat,
                quantity = catLines.Sum(x => x.Quantity),
                missingQuantity = catLines.Sum(x => x.MissingQty),
                subtotalAmount = catLines.Sum(x => x.Subtotal),
                taxAmount = catLines.Sum(x => x.Tax),
                shippingFee = catLines.Sum(x => x.Shipping),
                amount = catLines.Sum(x => x.GrossAmount)
            };
        }).ToList();

        return Results.Ok(new
        {
            filter = new
            {
                fromDate = effectiveFrom.ToString("yyyy-MM-dd"),
                toDate = effectiveTo.ToString("yyyy-MM-dd"),
                categoryId,
                supplierId,
                status
            },
            kpis = new
            {
                requestCount,
                unquotedRequestCount,
                rejectedOrReturnedCount,
                totalQuotedRequestAmount,
                subtotalOrderAmount,
                totalTaxAmount,
                totalShippingFee,
                totalOrderAmount,
                awaitingDeliveryCount,
                fullyReceivedCount,
                missingQuantity
            },
            charts = new
            {
                orderAmountByDate,
                requestsByStatus
            },
            categorySummary
        });
    }

    private static async Task<IResult> GetDetailsAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        long? categoryId,
        long? supplierId,
        string? status,
        AppDbContext db,
        CancellationToken ct)
    {
        var (effectiveFrom, effectiveTo) = ResolveDateRange(fromDate, toDate);
        if (effectiveFrom > effectiveTo)
        {
            return Results.Problem(
                statusCode: 400,
                title: "fromDate must be earlier than or equal to toDate.");
        }

        var fromUtc = DateTime.SpecifyKind(effectiveFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(effectiveTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var query = db.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.Quotation)
            .Include(po => po.Lines)
                .ThenInclude(l => l.ReceiptLines)
            .Include(po => po.Lines)
                .ThenInclude(l => l.QuotationLine)
                    .ThenInclude(ql => ql.RequestLine)
                        .ThenInclude(rl => rl.Category)
            .Where(po => po.OrderedAt >= fromUtc && po.OrderedAt < toExclusiveUtc);

        if (supplierId.HasValue)
            query = query.Where(po => po.SupplierId == supplierId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(po => po.Status == status.Trim());

        var orders = await query.OrderByDescending(po => po.OrderedAt).ToListAsync(ct);

        if (categoryId.HasValue)
        {
            orders = orders
                .Where(po => po.Lines.Any(l => l.QuotationLine.RequestLine.CategoryId == categoryId.Value))
                .ToList();
        }

        var rows = orders.SelectMany(po =>
        {
            var poSubtotal = po.Lines.Sum(l => l.Quantity * l.UnitPrice);
            var poShipping = po.Quotation?.ShippingFee ?? 0m;

            return po.Lines
                .Where(l => !categoryId.HasValue || l.QuotationLine.RequestLine.CategoryId == categoryId.Value)
                .Select(l =>
                {
                    var receivedQty = l.ReceiptLines.Sum(rl => rl.AcceptedQty);
                    var remainingQty = Math.Max(0, l.Quantity - receivedQty);
                    var lineSubtotal = l.Quantity * l.UnitPrice;
                    var lineTax = l.QuotationLine.TaxAmount * l.Quantity;
                    var allocatedShipping = poSubtotal > 0m
                        ? poShipping * (lineSubtotal / poSubtotal)
                        : (po.Lines.Count > 0 ? poShipping / po.Lines.Count : 0m);

                    return new
                    {
                        purchaseOrderId = po.Id,
                        po.PoNo,
                        po.Status,
                        orderedAt = po.OrderedAt,
                        supplierId = po.SupplierId,
                        supplierName = po.Supplier.Name,
                        categoryId = l.QuotationLine.RequestLine.CategoryId,
                        categoryCode = ResolveCategoryCode(l.QuotationLine.RequestLine.Category),
                        categoryName = l.QuotationLine.RequestLine.Category?.Name ?? "Uncategorized",
                        itemName = l.QuotationLine.RequestLine.ItemName,
                        orderedQuantity = l.Quantity,
                        receivedQuantity = receivedQty,
                        remainingQuantity = remainingQty,
                        unitPrice = l.UnitPrice,
                        subtotalAmount = lineSubtotal,
                        taxAmount = lineTax,
                        shippingFee = allocatedShipping,
                        lineAmount = lineSubtotal + lineTax + allocatedShipping
                    };
                });
        }).ToList();

        return Results.Ok(new
        {
            filter = new
            {
                fromDate = effectiveFrom.ToString("yyyy-MM-dd"),
                toDate = effectiveTo.ToString("yyyy-MM-dd"),
                categoryId,
                supplierId,
                status
            },
            totalRows = rows.Count,
            items = rows
        });
    }

    private static async Task<IResult> ExportAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        long? categoryId,
        long? supplierId,
        string? status,
        AppDbContext db,
        CancellationToken ct)
    {
        var (effectiveFrom, effectiveTo) = ResolveDateRange(fromDate, toDate);
        if (effectiveFrom > effectiveTo)
        {
            return Results.Problem(
                statusCode: 400,
                title: "fromDate must be earlier than or equal to toDate.");
        }

        var fromUtc = DateTime.SpecifyKind(effectiveFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(effectiveTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var orders = await db.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.Quotation)
            .Include(po => po.Lines)
                .ThenInclude(l => l.ReceiptLines)
            .Include(po => po.Lines)
                .ThenInclude(l => l.QuotationLine)
                    .ThenInclude(ql => ql.RequestLine)
                        .ThenInclude(rl => rl.Category)
            .Where(po => po.OrderedAt >= fromUtc && po.OrderedAt < toExclusiveUtc
                && (!supplierId.HasValue || po.SupplierId == supplierId.Value)
                && (string.IsNullOrWhiteSpace(status) || po.Status == status.Trim()))
            .OrderByDescending(po => po.OrderedAt)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("PoNo,Status,OrderedAtUtc,SupplierName,CategoryCode,CategoryName,ItemName,OrderedQty,ReceivedQty,RemainingQty,UnitPrice,SubtotalAmount,TaxAmount,ShippingFee,LineAmount");

        foreach (var po in orders)
        {
            var poSubtotal = po.Lines.Sum(l => l.Quantity * l.UnitPrice);
            var poShipping = po.Quotation?.ShippingFee ?? 0m;

            foreach (var l in po.Lines.Where(l => !categoryId.HasValue || l.QuotationLine.RequestLine.CategoryId == categoryId.Value))
            {
                var receivedQty = l.ReceiptLines.Sum(rl => rl.AcceptedQty);
                var remainingQty = Math.Max(0, l.Quantity - receivedQty);
                var lineSubtotal = l.Quantity * l.UnitPrice;
                var lineTax = l.QuotationLine.TaxAmount * l.Quantity;
                var allocatedShipping = poSubtotal > 0m
                    ? poShipping * (lineSubtotal / poSubtotal)
                    : (po.Lines.Count > 0 ? poShipping / po.Lines.Count : 0m);
                var lineAmount = lineSubtotal + lineTax + allocatedShipping;
                var catCode = ResolveCategoryCode(l.QuotationLine.RequestLine.Category);
                var catName = l.QuotationLine.RequestLine.Category?.Name ?? "Uncategorized";
                var itemName = l.QuotationLine.RequestLine.ItemName;

                sb.AppendLine(string.Join(",",
                    EscapeCsv(po.PoNo),
                    EscapeCsv(po.Status),
                    EscapeCsv(po.OrderedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    EscapeCsv(po.Supplier.Name),
                    EscapeCsv(catCode),
                    EscapeCsv(catName),
                    EscapeCsv(itemName),
                    l.Quantity.ToString(CultureInfo.InvariantCulture),
                    receivedQty.ToString(CultureInfo.InvariantCulture),
                    remainingQty.ToString(CultureInfo.InvariantCulture),
                    l.UnitPrice.ToString(CultureInfo.InvariantCulture),
                    lineSubtotal.ToString(CultureInfo.InvariantCulture),
                    lineTax.ToString(CultureInfo.InvariantCulture),
                    allocatedShipping.ToString(CultureInfo.InvariantCulture),
                    lineAmount.ToString(CultureInfo.InvariantCulture)));
            }
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"fo-dashboard-{effectiveFrom:yyyyMMdd}-{effectiveTo:yyyyMMdd}.csv";
        return Results.File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private static string ResolveCategoryCode(Entities.Category? category) =>
        category is null || string.IsNullOrWhiteSpace(category.Name)
            ? "UNCATEGORIZED"
            : $"CAT-{category.Id}";

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        return $"\"{text.Replace("\"", "\"\"")}\"";
    }
}
