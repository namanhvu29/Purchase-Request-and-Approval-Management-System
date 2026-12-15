using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Data;
using PurchaseRequests.Api.Entities;

namespace PurchaseRequests.Api.Receipts;

public sealed record CreateReceiptLineInput(
    long OrderLineId,
    int AcceptedQty
);

public sealed record CreateReceiptRequest(
    DateOnly? ReceivedDate,
    string? Note,
    List<CreateReceiptLineInput> Lines
);

public static class ReceiptEndpoints
{
    public static void MapReceiptEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/purchase-orders/{purchaseOrderId:long}/receipts")
            .RequireAuthorization();

        group.MapGet("", ListByOrderAsync);
        group.MapPost("", CreateAsync);
    }

    private static async Task<IResult> ListByOrderAsync(
        long purchaseOrderId,
        AppDbContext db,
        CancellationToken ct)
    {
        var exists = await db.PurchaseOrders.AnyAsync(po => po.Id == purchaseOrderId, ct);
        if (!exists)
            return Results.Problem(statusCode: 404, title: "Purchase order not found.");

        var receipts = await db.Receipts
            .AsNoTracking()
            .Where(r => r.PurchaseOrderId == purchaseOrderId)
            .OrderBy(r => r.DeliveryNo)
            .Select(r => new
            {
                r.Id,
                r.PurchaseOrderId,
                r.DeliveryNo,
                r.ReceivedDate,
                r.ReceivedBy,
                r.Note,
                lines = r.Lines.Select(l => new
                {
                    l.Id,
                    l.OrderLineId,
                    l.AcceptedQty
                })
            })
            .ToListAsync(ct);

        return Results.Ok(receipts);
    }

    private static async Task<IResult> CreateAsync(
        long purchaseOrderId,
        CreateReceiptRequest input,
        AppDbContext db,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        if (input.Lines is null || input.Lines.Count == 0)
            return Results.Problem(statusCode: 400, title: "At least one receipt line is required.");

        if (input.Lines.Any(x => x.AcceptedQty <= 0))
            return Results.Problem(statusCode: 400, title: "Accepted quantity must be greater than zero.");

        if (input.Lines.Select(x => x.OrderLineId).Distinct().Count() != input.Lines.Count)
            return Results.Problem(statusCode: 400, title: "Duplicate order line IDs are not allowed in a single receipt.");

        long? actorId = long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedId)
            ? parsedId
            : null;

        if (actorId is null)
            return Results.Problem(statusCode: 401, title: "Valid user ID is required to record a receipt.");

        var po = await db.PurchaseOrders
            .Include(x => x.Lines)
                .ThenInclude(l => l.QuotationLine)
                    .ThenInclude(ql => ql.RequestLine)
            .Include(x => x.Lines)
                .ThenInclude(l => l.ReceiptLines)
            .Include(x => x.Receipts)
            .FirstOrDefaultAsync(x => x.Id == purchaseOrderId, ct);

        if (po is null)
            return Results.Problem(statusCode: 404, title: "Purchase order not found.");

        var orderLineMap = po.Lines.ToDictionary(l => l.Id);

        foreach (var lineInput in input.Lines)
        {
            if (!orderLineMap.TryGetValue(lineInput.OrderLineId, out var orderLine))
                return Results.Problem(statusCode: 400, title: $"Order line {lineInput.OrderLineId} does not belong to purchase order {purchaseOrderId}.");

            var approvedQty = orderLine.QuotationLine.RequestLine.Quantity;
            var maxAllowedQty = Math.Min(orderLine.Quantity, approvedQty);
            var alreadyAcceptedQty = orderLine.ReceiptLines.Sum(rl => rl.AcceptedQty);

            if (alreadyAcceptedQty + lineInput.AcceptedQty > maxAllowedQty)
            {
                db.AuditLogs.Add(new AuditLog
                {
                    ActorId = actorId,
                    EntityType = nameof(PurchaseOrder),
                    EntityId = po.Id,
                    Action = "ReceiptOverQuantityBlocked",
                    NewValues = JsonSerializer.Serialize(new
                    {
                        purchaseOrderId = po.Id,
                        orderLineId = orderLine.Id,
                        alreadyAcceptedQty,
                        attemptedQty = lineInput.AcceptedQty,
                        orderedQty = orderLine.Quantity,
                        approvedQty,
                        maxAllowedQty
                    }),
                    OccurredAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync(ct);

                return Results.Problem(
                    statusCode: 409,
                    title: $"Accepted quantity exceeds allowed limit for order line {orderLine.Id} (max allowed: {maxAllowedQty}, already received: {alreadyAcceptedQty}).");
            }
        }

        var nextDeliveryNo = po.Receipts.Count == 0 ? 1 : po.Receipts.Max(r => r.DeliveryNo) + 1;
        var receivedDate = input.ReceivedDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var nowUtc = DateTime.UtcNow;

        var receipt = new Receipt
        {
            PurchaseOrderId = po.Id,
            DeliveryNo = nextDeliveryNo,
            ReceivedDate = receivedDate,
            ReceivedBy = actorId.Value,
            Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(),
            Lines = input.Lines.Select(x => new ReceiptLine
            {
                OrderLineId = x.OrderLineId,
                AcceptedQty = x.AcceptedQty
            }).ToList()
        };

        db.Receipts.Add(receipt);

        // Tính lại tổng nhận sau đợt này để cập nhật trạng thái PO
        var addedByLine = input.Lines.ToDictionary(x => x.OrderLineId, x => x.AcceptedQty);
        var oldStatus = po.Status;

        var isFullyReceived = po.Lines.All(ol =>
        {
            var maxAllowedQty = Math.Min(ol.Quantity, ol.QuotationLine.RequestLine.Quantity);
            var totalAfter = ol.ReceiptLines.Sum(rl => rl.AcceptedQty) + addedByLine.GetValueOrDefault(ol.Id, 0);
            return totalAfter >= maxAllowedQty;
        });

        // [Giả định] Trạng thái PO khi giao đủ / giao thiếu
        po.Status = isFullyReceived ? "Received" : "PartiallyReceived";

        await db.SaveChangesAsync(ct);

        db.AuditLogs.Add(new AuditLog
        {
            ActorId = actorId,
            EntityType = nameof(Receipt),
            EntityId = receipt.Id,
            Action = "ReceiptRecorded",
            OldValues = JsonSerializer.Serialize(new { purchaseOrderStatus = oldStatus }),
            NewValues = JsonSerializer.Serialize(new
            {
                receipt.Id,
                receipt.PurchaseOrderId,
                receipt.DeliveryNo,
                receipt.ReceivedDate,
                purchaseOrderStatus = po.Status,
                lines = receipt.Lines.Select(l => new { l.OrderLineId, l.AcceptedQty })
            }),
            OccurredAt = nowUtc
        });
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/purchase-orders/{po.Id}/receipts/{receipt.Id}", new
        {
            receipt.Id,
            receipt.PurchaseOrderId,
            receipt.DeliveryNo,
            receipt.ReceivedDate,
            receipt.ReceivedBy,
            receipt.Note,
            purchaseOrderStatus = po.Status,
            lines = receipt.Lines.Select(l => new
            {
                l.Id,
                l.OrderLineId,
                l.AcceptedQty
            })
        });
    }
}
