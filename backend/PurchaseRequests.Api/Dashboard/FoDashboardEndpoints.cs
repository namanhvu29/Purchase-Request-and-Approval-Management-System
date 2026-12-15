using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Requests;

namespace PurchaseRequests.Api.Dashboard;

public static class FoDashboardEndpoints
{
    private const string UncategorizedCode = "UNCATEGORIZED";
    private const string UncategorizedName = "Uncategorized";

    private static readonly RequestStatus[] AwaitingDeliveryStatuses =
        [RequestStatus.Ordered, RequestStatus.PartiallyReceived];

    private static readonly RequestStatus[] FullyReceivedStatuses =
        [RequestStatus.Received, RequestStatus.Closed];

    private static readonly RequestStatus[] RejectedOrReturnedStatuses =
        [RequestStatus.Rejected, RequestStatus.Returned, RequestStatus.QuotationReturned];

    public static void MapFoDashboardEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/dashboard/fo")
            .RequireAuthorization(Policies.FinanceOfficer);

        group.MapGet("/summary", GetSummaryAsync);
        group.MapGet("/details", GetDetailsAsync);
        group.MapGet("/export", ExportAsync);
    }

    private sealed record ParsedFilters(
        DateOnly FromDate,
        DateOnly ToDate,
        DateTime FromUtc,
        DateTime ToExclusiveUtc,
        string? CategoryFilterCode,
        Guid? SupplierId,
        string? Status);

    private sealed record OrderWithRequest(
        PurchaseOrder Order,
        PurchaseRequest Request);

    private sealed record AllocatedOrderLine(
        Guid OrderId,
        string PoNo,
        string Status,
        DateTime OrderedAtUtc,
        Guid SupplierId,
        string SupplierName,
        bool IsAwaiting,
        int CategoryId,
        string CategoryCode,
        string CategoryName,
        string ItemName,
        int OrderedQuantity,
        int ReceivedQuantity,
        int RemainingQuantity,
        decimal UnitPrice,
        decimal SubtotalAmount,
        decimal TaxAmount,
        decimal ShippingFee,
        decimal LineAmount);

    private static (ParsedFilters? Filters, IResult? Error) TryParseFilters(
        DateOnly? fromDate,
        DateOnly? toDate,
        string? categoryId,
        string? categoryCode,
        string? supplierId,
        string? status,
        IReadOnlyList<ProductCategory> categories)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveTo = toDate ?? today;
        var effectiveFrom = fromDate ?? new DateOnly(effectiveTo.Year, effectiveTo.Month, 1);
        if (effectiveFrom > effectiveTo)
        {
            return (null, Results.Problem(
                statusCode: 400,
                title: "fromDate must be earlier than or equal to toDate."));
        }

        Guid? parsedSupplierId = null;
        if (!string.IsNullOrWhiteSpace(supplierId))
        {
            if (!Guid.TryParse(supplierId.Trim(), out var guid))
            {
                return (null, Results.Problem(
                    statusCode: 400,
                    title: "Invalid supplierId format."));
            }
            parsedSupplierId = guid;
        }

        var rawCategory = !string.IsNullOrWhiteSpace(categoryId)
            ? categoryId.Trim()
            : (!string.IsNullOrWhiteSpace(categoryCode) ? categoryCode.Trim() : null);

        string? resolvedCategoryCode = null;
        if (rawCategory is not null)
        {
            if (string.Equals(rawCategory, UncategorizedCode, StringComparison.OrdinalIgnoreCase) || rawCategory == "0")
            {
                resolvedCategoryCode = UncategorizedCode;
            }
            else
            {
                var matched = categories.FirstOrDefault(c =>
                    string.Equals(c.Code, rawCategory, StringComparison.OrdinalIgnoreCase) ||
                    (int.TryParse(rawCategory, CultureInfo.InvariantCulture, out var sortOrder) && c.SortOrder == sortOrder));
                resolvedCategoryCode = matched?.Code ?? rawCategory.ToUpperInvariant();
            }
        }

        var fromUtc = DateTime.SpecifyKind(effectiveFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(effectiveTo.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();

        return (new ParsedFilters(
            effectiveFrom,
            effectiveTo,
            fromUtc,
            toExclusiveUtc,
            resolvedCategoryCode,
            parsedSupplierId,
            normalizedStatus), null);
    }

    private static bool MatchesCategory(string? requestCategoryCode, string? categoryFilterCode)
    {
        if (categoryFilterCode is null) return true;
        if (string.Equals(categoryFilterCode, UncategorizedCode, StringComparison.OrdinalIgnoreCase))
            return string.IsNullOrWhiteSpace(requestCategoryCode);
        return string.Equals(requestCategoryCode, categoryFilterCode, StringComparison.OrdinalIgnoreCase);
    }

    private static (int CategoryId, string CategoryCode, string CategoryName) ResolveCategoryMeta(
        string? requestCategoryCode,
        IReadOnlyDictionary<string, ProductCategory> categoryMap)
    {
        if (!string.IsNullOrWhiteSpace(requestCategoryCode) &&
            categoryMap.TryGetValue(requestCategoryCode, out var cat))
        {
            return (cat.SortOrder, cat.Code, cat.Name);
        }

        return (0, UncategorizedCode, UncategorizedName);
    }

    private static string FormatPoNo(Guid orderId) =>
        $"PO-{orderId.ToString("N")[..8].ToUpperInvariant()}";

    private static decimal ComputeQuotationGrandTotal(Quotation quote, IReadOnlyDictionary<Guid, int> lineQtyById)
    {
        var subtotal = quote.Lines.Sum(l => l.UnitPrice * lineQtyById.GetValueOrDefault(l.RequestLineId));
        var tax = decimal.Round(subtotal * quote.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
        return subtotal + tax + quote.ShippingFee;
    }

    private static async Task<List<OrderWithRequest>> LoadFilteredOrdersAsync(
        RequestDbContext db,
        ParsedFilters filters,
        CancellationToken ct)
    {
        var ordersQuery = db.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Lines)
            .Include(po => po.Receipts)
                .ThenInclude(r => r.Lines)
            .Where(po => po.CreatedAtUtc >= filters.FromUtc && po.CreatedAtUtc < filters.ToExclusiveUtc);

        if (filters.SupplierId.HasValue)
            ordersQuery = ordersQuery.Where(po => po.SupplierId == filters.SupplierId.Value);

        var orders = await ordersQuery
            .OrderByDescending(po => po.CreatedAtUtc)
            .ToListAsync(ct);

        if (orders.Count == 0) return [];

        var requestIds = orders.Select(po => po.RequestId).Distinct().ToList();
        var requestMap = await db.Requests
            .AsNoTracking()
            .Where(r => !r.IsDeleted && requestIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, ct);

        return orders
            .Where(po => requestMap.ContainsKey(po.RequestId))
            .Select(po => new OrderWithRequest(po, requestMap[po.RequestId]))
            .Where(x => filters.Status is null ||
                        string.Equals(x.Request.Status.ToString(), filters.Status, StringComparison.OrdinalIgnoreCase))
            .Where(x => MatchesCategory(x.Request.CategoryCode, filters.CategoryFilterCode))
            .ToList();
    }

    private static List<AllocatedOrderLine> AllocateLines(
        IEnumerable<OrderWithRequest> orders,
        IReadOnlyDictionary<string, ProductCategory> categoryMap)
    {
        return orders.SelectMany(item =>
        {
            var po = item.Order;
            var req = item.Request;
            var poStatus = req.Status.ToString();
            var isAwaiting = AwaitingDeliveryStatuses.Contains(req.Status);
            var (catId, catCode, catName) = ResolveCategoryMeta(req.CategoryCode, categoryMap);

            var poSubtotal = po.Lines.Sum(l => l.Quantity * l.UnitPrice);
            var receivedByLineId = po.Receipts
                .SelectMany(r => r.Lines)
                .GroupBy(rl => rl.PurchaseOrderLineId)
                .ToDictionary(g => g.Key, g => g.Sum(rl => rl.Quantity));

            return po.Lines.Select(l =>
            {
                var receivedQty = receivedByLineId.GetValueOrDefault(l.Id);
                var remainingQty = Math.Max(0, l.Quantity - receivedQty);
                var lineSubtotal = l.Quantity * l.UnitPrice;
                var lineTax = poSubtotal > 0m
                    ? po.TaxAmount * (lineSubtotal / poSubtotal)
                    : (po.Lines.Count > 0 ? po.TaxAmount / po.Lines.Count : 0m);
                var allocatedShipping = poSubtotal > 0m
                    ? po.ShippingFee * (lineSubtotal / poSubtotal)
                    : (po.Lines.Count > 0 ? po.ShippingFee / po.Lines.Count : 0m);

                return new AllocatedOrderLine(
                    OrderId: po.Id,
                    PoNo: FormatPoNo(po.Id),
                    Status: poStatus,
                    OrderedAtUtc: po.CreatedAtUtc,
                    SupplierId: po.SupplierId,
                    SupplierName: po.SupplierName,
                    IsAwaiting: isAwaiting,
                    CategoryId: catId,
                    CategoryCode: catCode,
                    CategoryName: catName,
                    ItemName: l.ProductName,
                    OrderedQuantity: l.Quantity,
                    ReceivedQuantity: receivedQty,
                    RemainingQuantity: remainingQty,
                    UnitPrice: l.UnitPrice,
                    SubtotalAmount: lineSubtotal,
                    TaxAmount: lineTax,
                    ShippingFee: allocatedShipping,
                    LineAmount: lineSubtotal + lineTax + allocatedShipping);
            });
        }).ToList();
    }

    private static async Task<IResult> GetSummaryAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        string? categoryId,
        string? categoryCode,
        string? supplierId,
        string? status,
        RequestDbContext db,
        CancellationToken ct)
    {
        var allCategories = await db.ProductCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ToListAsync(ct);

        var (filters, error) = TryParseFilters(fromDate, toDate, categoryId, categoryCode, supplierId, status, allCategories);
        if (error is not null || filters is null) return error!;

        var categoryMap = allCategories.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

        // 1. Đề xuất: đề xuất chưa có báo giá vẫn tính số lượng, giá trị tiền trả null
        var allRequests = await db.Requests
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .Include(r => r.Lines)
            .Include(r => r.History)
            .Include(r => r.Quotations)
                .ThenInclude(q => q.Lines)
            .ToListAsync(ct);

        var includeDraft = string.Equals(filters.Status, nameof(RequestStatus.Draft), StringComparison.OrdinalIgnoreCase);

        var requestRows = allRequests
            .Where(r => includeDraft || r.Status != RequestStatus.Draft)
            .Where(r =>
            {
                var submittedAt = r.History
                    .Where(h => h.ToStatus == RequestStatus.Submitted)
                    .Select(h => (DateTime?)h.AtUtc)
                    .Max() ?? r.CreatedAtUtc;
                return submittedAt >= filters.FromUtc && submittedAt < filters.ToExclusiveUtc;
            })
            .Where(r => filters.Status is null ||
                        string.Equals(r.Status.ToString(), filters.Status, StringComparison.OrdinalIgnoreCase))
            .Where(r => MatchesCategory(r.CategoryCode, filters.CategoryFilterCode))
            .Where(r => !filters.SupplierId.HasValue || r.Quotations.Any(q => q.SupplierId == filters.SupplierId.Value))
            .ToList();

        var lineQtyByRequestId = requestRows.ToDictionary(
            r => r.Id,
            r => (IReadOnlyDictionary<Guid, int>)r.Lines.ToDictionary(l => l.Id, l => l.Quantity));

        var requestCount = requestRows.Count;
        var unquotedRequestCount = requestRows.Count(r => r.Quotations.Count == 0);
        var rejectedOrReturnedCount = requestRows.Count(r =>
            RejectedOrReturnedStatuses.Contains(r.Status) ||
            r.History.Any(h => RejectedOrReturnedStatuses.Contains(h.ToStatus)));

        var quotedValues = requestRows
            .SelectMany(r => r.Quotations
                .Where(q => !filters.SupplierId.HasValue || q.SupplierId == filters.SupplierId.Value)
                .Select(q => ComputeQuotationGrandTotal(q, lineQtyByRequestId[r.Id])))
            .ToList();

        decimal? totalQuotedRequestAmount = quotedValues.Count > 0 ? quotedValues.Sum() : null;

        var requestsByStatus = requestRows
            .GroupBy(r => r.Status.ToString())
            .Select(g =>
            {
                var statusAmounts = g.SelectMany(r => r.Quotations
                    .Where(q => !filters.SupplierId.HasValue || q.SupplierId == filters.SupplierId.Value)
                    .Select(q => ComputeQuotationGrandTotal(q, lineQtyByRequestId[r.Id])))
                    .ToList();

                return new
                {
                    status = g.Key,
                    count = g.Count(),
                    unquotedCount = g.Count(r => r.Quotations.Count == 0),
                    amount = statusAmounts.Count > 0 ? (decimal?)statusAmounts.Sum() : null
                };
            })
            .OrderByDescending(x => x.count)
            .ToList();

        // 2. Đơn mua hàng (PO), trạng thái giao hàng, thuế & phí vận chuyển
        var ordersInRange = await LoadFilteredOrdersAsync(db, filters, ct);
        var allocatedLines = AllocateLines(ordersInRange, categoryMap);
        var hasOrders = ordersInRange.Count > 0;

        decimal? subtotalOrderAmount = hasOrders ? ordersInRange.Sum(x => x.Order.Subtotal) : null;
        decimal? totalTaxAmount = hasOrders ? ordersInRange.Sum(x => x.Order.TaxAmount) : null;
        decimal? totalShippingFee = hasOrders ? ordersInRange.Sum(x => x.Order.ShippingFee) : null;
        decimal? totalOrderAmount = hasOrders ? ordersInRange.Sum(x => x.Order.GrandTotal) : null;

        var awaitingDeliveryCount = ordersInRange.Count(x => AwaitingDeliveryStatuses.Contains(x.Request.Status));
        var fullyReceivedCount = ordersInRange.Count(x => FullyReceivedStatuses.Contains(x.Request.Status));
        var missingQuantity = hasOrders ? allocatedLines.Sum(x => x.RemainingQuantity) : 0;

        var orderAmountByDate = ordersInRange
            .GroupBy(x => DateOnly.FromDateTime(DateTime.SpecifyKind(x.Order.CreatedAtUtc, DateTimeKind.Utc)))
            .Select(g => new
            {
                date = g.Key.ToString("yyyy-MM-dd"),
                subtotalAmount = g.Sum(x => x.Order.Subtotal),
                taxAmount = g.Sum(x => x.Order.TaxAmount),
                shippingFee = g.Sum(x => x.Order.ShippingFee),
                amount = (decimal?)g.Sum(x => x.Order.GrandTotal),
                orderCount = g.Count()
            })
            .OrderBy(x => x.date)
            .ToList();

        // 3. Bảng tổng hợp theo danh mục: trả đủ mọi danh mục (kể cả chưa có đơn -> giá trị 0)
        var summaryCategories = allCategories
            .Where(c => filters.CategoryFilterCode is null ||
                        string.Equals(c.Code, filters.CategoryFilterCode, StringComparison.OrdinalIgnoreCase))
            .Select(c => (Id: c.SortOrder, Code: c.Code, Name: c.Name))
            .ToList();

        var hasUncategorized =
            string.Equals(filters.CategoryFilterCode, UncategorizedCode, StringComparison.OrdinalIgnoreCase) ||
            requestRows.Any(r => string.IsNullOrWhiteSpace(r.CategoryCode)) ||
            ordersInRange.Any(x => string.IsNullOrWhiteSpace(x.Request.CategoryCode));

        if (hasUncategorized)
            summaryCategories.Add((Id: 0, Code: UncategorizedCode, Name: UncategorizedName));

        var categorySummary = summaryCategories.Select(cat =>
        {
            var catLines = allocatedLines
                .Where(x => string.Equals(x.CategoryCode, cat.Code, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var reqCountForCat = requestRows.Count(r =>
                string.Equals(
                    string.IsNullOrWhiteSpace(r.CategoryCode) ? UncategorizedCode : r.CategoryCode,
                    cat.Code,
                    StringComparison.OrdinalIgnoreCase));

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
                categoryCode = cat.Code,
                categoryName = cat.Name,
                requestCount = reqCountForCat,
                awaitingDeliveryOrderCount = awaitingOrdersForCat,
                orderCount = orderCountForCat,
                quantity = catLines.Sum(x => x.OrderedQuantity),
                missingQuantity = catLines.Sum(x => x.RemainingQuantity),
                subtotalAmount = catLines.Sum(x => x.SubtotalAmount),
                taxAmount = catLines.Sum(x => x.TaxAmount),
                shippingFee = catLines.Sum(x => x.ShippingFee),
                amount = catLines.Sum(x => x.LineAmount)
            };
        }).ToList();

        return Results.Ok(new
        {
            filter = new
            {
                fromDate = filters.FromDate.ToString("yyyy-MM-dd"),
                toDate = filters.ToDate.ToString("yyyy-MM-dd"),
                categoryId = filters.CategoryFilterCode,
                supplierId = filters.SupplierId,
                status = filters.Status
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
        string? categoryId,
        string? categoryCode,
        string? supplierId,
        string? status,
        RequestDbContext db,
        CancellationToken ct)
    {
        var allCategories = await db.ProductCategories.AsNoTracking().ToListAsync(ct);
        var (filters, error) = TryParseFilters(fromDate, toDate, categoryId, categoryCode, supplierId, status, allCategories);
        if (error is not null || filters is null) return error!;

        var categoryMap = allCategories.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var orders = await LoadFilteredOrdersAsync(db, filters, ct);
        var allocated = AllocateLines(orders, categoryMap);

        var rows = allocated.Select(l => new
        {
            purchaseOrderId = l.OrderId,
            poNo = l.PoNo,
            status = l.Status,
            orderedAt = l.OrderedAtUtc,
            supplierId = l.SupplierId,
            supplierName = l.SupplierName,
            categoryId = l.CategoryId,
            categoryCode = l.CategoryCode,
            categoryName = l.CategoryName,
            itemName = l.ItemName,
            orderedQuantity = l.OrderedQuantity,
            receivedQuantity = l.ReceivedQuantity,
            remainingQuantity = l.RemainingQuantity,
            unitPrice = l.UnitPrice,
            subtotalAmount = l.SubtotalAmount,
            taxAmount = l.TaxAmount,
            shippingFee = l.ShippingFee,
            lineAmount = l.LineAmount
        }).ToList();

        return Results.Ok(new
        {
            filter = new
            {
                fromDate = filters.FromDate.ToString("yyyy-MM-dd"),
                toDate = filters.ToDate.ToString("yyyy-MM-dd"),
                categoryId = filters.CategoryFilterCode,
                supplierId = filters.SupplierId,
                status = filters.Status
            },
            totalRows = rows.Count,
            items = rows
        });
    }

    private static async Task<IResult> ExportAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        string? categoryId,
        string? categoryCode,
        string? supplierId,
        string? status,
        RequestDbContext db,
        CancellationToken ct)
    {
        var allCategories = await db.ProductCategories.AsNoTracking().ToListAsync(ct);
        var (filters, error) = TryParseFilters(fromDate, toDate, categoryId, categoryCode, supplierId, status, allCategories);
        if (error is not null || filters is null) return error!;

        var categoryMap = allCategories.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var orders = await LoadFilteredOrdersAsync(db, filters, ct);
        var allocated = AllocateLines(orders, categoryMap);

        var sb = new StringBuilder();
        sb.AppendLine("PoNo,Status,OrderedAtUtc,SupplierName,CategoryCode,CategoryName,ItemName,OrderedQty,ReceivedQty,RemainingQty,UnitPrice,SubtotalAmount,TaxAmount,ShippingFee,LineAmount");

        foreach (var l in allocated)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(l.PoNo),
                EscapeCsv(l.Status),
                EscapeCsv(l.OrderedAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                EscapeCsv(l.SupplierName),
                EscapeCsv(l.CategoryCode),
                EscapeCsv(l.CategoryName),
                EscapeCsv(l.ItemName),
                l.OrderedQuantity.ToString(CultureInfo.InvariantCulture),
                l.ReceivedQuantity.ToString(CultureInfo.InvariantCulture),
                l.RemainingQuantity.ToString(CultureInfo.InvariantCulture),
                l.UnitPrice.ToString(CultureInfo.InvariantCulture),
                l.SubtotalAmount.ToString(CultureInfo.InvariantCulture),
                l.TaxAmount.ToString(CultureInfo.InvariantCulture),
                l.ShippingFee.ToString(CultureInfo.InvariantCulture),
                l.LineAmount.ToString(CultureInfo.InvariantCulture)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"fo-dashboard-{filters.FromDate:yyyyMMdd}-{filters.ToDate:yyyyMMdd}.csv";
        return Results.File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        return $"\"{text.Replace("\"", "\"\"")}\"";
    }
}
