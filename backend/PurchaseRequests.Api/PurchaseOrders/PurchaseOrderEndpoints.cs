using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Data;
using PurchaseRequests.Api.Entities;

namespace PurchaseRequests.Api.PurchaseOrders;

public sealed record CreatePurchaseOrderRequest(
    long RequestId,
    long QuotationId,
    string? PoNo,
    string? Currency
);

public static class PurchaseOrderEndpoints
{
    public static void MapPurchaseOrderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/purchase-orders")
            .RequireAuthorization();

        group.MapGet("", ListAsync);
        group.MapGet("/{id:long}", GetByIdAsync);
        group.MapPost("", CreateAsync);
    }

    private static async Task<IResult> ListAsync(AppDbContext db, CancellationToken ct)
    {
        var items = await db.PurchaseOrders
            .AsNoTracking()
            .OrderByDescending(po => po.OrderedAt)
            .Select(po => new
            {
                po.Id,
                po.PoNo,
                po.RequestId,
                po.QuotationId,
                po.SupplierId,
                po.Currency,
                po.Status,
                po.OrderedAt
            })
            .ToListAsync(ct);

        return Results.Ok(items);
    }

    private static async Task<IResult> GetByIdAsync(long id, AppDbContext db, CancellationToken ct)
    {
        var po = await db.PurchaseOrders
            .AsNoTracking()
            .Include(x => x.Lines)
            .ThenInclude(l => l.ReceiptLines)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (po is null)
            return Results.Problem(statusCode: 404, title: "Purchase order not found.");

        return Results.Ok(new
        {
            po.Id,
            po.PoNo,
            po.RequestId,
            po.QuotationId,
            po.SupplierId,
            po.Currency,
            po.Status,
            po.OrderedAt,
            lines = po.Lines.Select(l =>
            {
                var receivedQty = l.ReceiptLines.Sum(rl => rl.AcceptedQty);
                return new
                {
                    l.Id,
                    l.PurchaseOrderId,
                    l.QuotationLineId,
                    orderedQuantity = l.Quantity,
                    l.UnitPrice,
                    receivedQty,
                    remainingQuantity = l.Quantity - receivedQty
                };
            })
        });
    }

    private static async Task<IResult> CreateAsync(
        CreatePurchaseOrderRequest input,
        AppDbContext db,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        long? actorId = long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedId)
            ? parsedId
            : null;

        var poNo = string.IsNullOrWhiteSpace(input.PoNo)
            ? $"PO-{input.RequestId}-{input.QuotationId}"
            : input.PoNo.Trim();

        // 1. Chống tạo PO trùng theo QuotationId / RequestId / PoNo
        var duplicateByQuotation = await db.PurchaseOrders.AnyAsync(x => x.QuotationId == input.QuotationId, ct);
        var duplicateByRequest = await db.PurchaseOrders.AnyAsync(x => x.RequestId == input.RequestId, ct);
        var duplicateByPoNo = await db.PurchaseOrders.AnyAsync(x => x.PoNo == poNo, ct);

        if (duplicateByQuotation || duplicateByRequest || duplicateByPoNo)
        {
            db.AuditLogs.Add(new AuditLog
            {
                ActorId = actorId,
                EntityType = nameof(PurchaseOrder),
                EntityId = input.QuotationId,
                Action = "PurchaseOrderDuplicateBlocked",
                NewValues = JsonSerializer.Serialize(new
                {
                    input.RequestId,
                    input.QuotationId,
                    poNo,
                    duplicateByQuotation,
                    duplicateByRequest,
                    duplicateByPoNo
                }),
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync(ct);

            return Results.Problem(
                statusCode: 409,
                title: "Duplicate purchase order is not allowed for this quotation, request, or PO number.");
        }

        // 2. Kiểm tra Quotation & RequestRevision & dòng hàng
        var quotation = await db.Quotations
            .Include(q => q.Lines)
            .ThenInclude(ql => ql.RequestLine)
            .Include(q => q.RequestRevision)
            .ThenInclude(rr => rr.Request)
            .FirstOrDefaultAsync(q => q.Id == input.QuotationId, ct);

        if (quotation is null || quotation.RequestRevision.RequestId != input.RequestId)
            return Results.Problem(statusCode: 404, title: "Quotation or matching request was not found.");

        if (!string.Equals(quotation.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            return Results.Problem(
                statusCode: 422,
                title: "Only an approved quotation can be converted into a purchase order.");
        }

        if (quotation.Lines.Count == 0)
            return Results.Problem(statusCode: 422, title: "Quotation has no line items.");

        // 3. [Giả định] Kiểm tra xác nhận ngân sách mới nhất của báo giá khớp giá trị hiện tại
        var latestConfirmation = await db.BudgetConfirmations
            .Where(bc => bc.QuotationId == quotation.Id)
            .OrderByDescending(bc => bc.ConfirmedAt)
            .ThenByDescending(bc => bc.Id)
            .FirstOrDefaultAsync(ct);

        if (latestConfirmation is null ||
            !string.Equals(latestConfirmation.Result, "Approved", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(latestConfirmation.Result, "Passed", StringComparison.OrdinalIgnoreCase))
        {
            return Results.Problem(
                statusCode: 422,
                title: "Valid budget confirmation is required before creating a purchase order.");
        }

        if (latestConfirmation.CheckedAmount != quotation.TotalAmount)
        {
            return Results.Problem(
                statusCode: 422,
                title: "Quotation amount changed after budget confirmation; re-confirm budget first.");
        }

        // 4. Tạo PurchaseOrder + OrderLine (không vượt số lượng RequestLine đã duyệt)
        var orderLines = new List<OrderLine>();
        foreach (var ql in quotation.Lines)
        {
            var maxAllowedQty = ql.RequestLine.Quantity;
            if (maxAllowedQty <= 0)
                return Results.Problem(statusCode: 422, title: $"Invalid approved quantity on request line {ql.RequestLineId}.");

            orderLines.Add(new OrderLine
            {
                QuotationLineId = ql.Id,
                Quantity = maxAllowedQty,
                UnitPrice = ql.UnitPrice
            });
        }

        var nowUtc = DateTime.UtcNow;
        var currency = string.IsNullOrWhiteSpace(input.Currency) ? quotation.Currency : input.Currency.Trim();

        var purchaseOrder = new PurchaseOrder
        {
            PoNo = poNo,
            RequestId = input.RequestId,
            QuotationId = quotation.Id,
            SupplierId = quotation.SupplierId,
            Currency = currency,
            Status = "Issued",
            OrderedAt = nowUtc,
            Lines = orderLines
        };

        // [Giả định] Cập nhật trạng thái Request nếu chưa đồng bộ
        quotation.RequestRevision.Request.CurrentStatus = "Ordered";

        db.PurchaseOrders.Add(purchaseOrder);
        await db.SaveChangesAsync(ct);

        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            EntityType = nameof(PurchaseOrder),
            EntityId = purchaseOrder.Id,
            Action = "PurchaseOrderCreated",
            NewValues = JsonSerializer.Serialize(new
            {
                purchaseOrder.Id,
                purchaseOrder.PoNo,
                purchaseOrder.RequestId,
                purchaseOrder.QuotationId,
                purchaseOrder.SupplierId,
                purchaseOrder.Status
            }),
            OccurredAt = nowUtc
        });
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/purchase-orders/{purchaseOrder.Id}", new
        {
            purchaseOrder.Id,
            purchaseOrder.PoNo,
            purchaseOrder.RequestId,
            purchaseOrder.QuotationId,
            purchaseOrder.SupplierId,
            purchaseOrder.Currency,
            purchaseOrder.Status,
            purchaseOrder.OrderedAt,
            lines = purchaseOrder.Lines.Select(l => new
            {
                l.Id,
                l.QuotationLineId,
                l.Quantity,
                l.UnitPrice
            })
        });
    }
}
