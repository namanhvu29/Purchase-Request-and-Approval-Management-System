using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Requests;

namespace PurchaseRequests.Api.Orders;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var routes = app.MapGroup("/api/requests/{requestId:guid}/order").RequireAuthorization();
        routes.MapGet("", Get);
        routes.MapPost("", Create).RequireAuthorization(Policies.ProcurementOfficer);
        routes.MapPost("/receipts", Receive).RequireAuthorization(Policies.FinanceOfficer);
        routes.MapPost("/handover", SignHandover).RequireAuthorization(Policies.FinanceOfficer);
        routes.MapPost("/document-transfer", TransferDocuments).RequireAuthorization(Policies.FinanceOfficer);
        routes.MapPost("/close", Close).RequireAuthorization(Policies.FinanceOfficer);
    }

    static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    static string Role(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role)!;
    static IResult Bad(string message) => Results.Problem(statusCode: 400, title: message);
    static IResult Conflict(string message) => Results.Problem(statusCode: 409, title: message);
    static IResult Forbidden() => Results.Problem(statusCode: 403, title: "Not authorized for this order.");
    static IResult Missing() => Results.Problem(statusCode: 404, title: "Resource not found.");
    static Task<PurchaseOrder?> FindOrder(Guid requestId, RequestDbContext db) =>
        db.PurchaseOrders.Include(x => x.Lines).Include(x => x.Receipts).ThenInclude(x => x.Lines)
            .Include(x => x.Handover).Include(x => x.DocumentTransfer)
            .FirstOrDefaultAsync(x => x.RequestId == requestId);

    static object Detail(PurchaseOrder order, PurchaseRequest request) => new
    {
        order.Id, order.RequestId, order.QuotationId, order.SupplierId, order.SupplierName, order.Currency,
        order.Subtotal, order.TaxAmount, order.ShippingFee, order.GrandTotal, order.CreatedBy, order.CreatedAtUtc,
        status = request.Status.ToString(), request.Version,
        lines = order.Lines.OrderBy(x => x.ProductName).Select(x => new {
            x.Id, x.RequestLineId, x.ProductName, x.Quantity, x.UnitPrice,
            receivedQuantity = order.Receipts.SelectMany(r => r.Lines).Where(r => r.PurchaseOrderLineId == x.Id).Sum(r => r.Quantity),
            remainingQuantity = x.Quantity - order.Receipts.SelectMany(r => r.Lines).Where(r => r.PurchaseOrderLineId == x.Id).Sum(r => r.Quantity)
        }),
        receipts = order.Receipts.OrderBy(x => x.ReceivedAtUtc).Select(x => new {
            x.Id, x.RecordedBy, x.ReceivedAtUtc,
            lines = x.Lines.Select(y => new { y.PurchaseOrderLineId, y.Quantity })
        }),
        handover = order.Handover is null ? null : new { order.Handover.SignedBy, order.Handover.SignedAtUtc, order.Handover.Note },
        documentTransfer = order.DocumentTransfer is null ? null : new {
            order.DocumentTransfer.TransferredBy, order.DocumentTransfer.TransferredAtUtc, order.DocumentTransfer.Note }
    };

    static void Record(RequestDbContext db, PurchaseRequest request, string action, string actor,
        RequestStatus previous, object snapshot)
    {
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory {
            RequestId = request.Id, ActorId = actor, Action = action, FromStatus = previous,
            ToStatus = request.Status, Version = request.Version, SnapshotJson = JsonSerializer.Serialize(snapshot)
        });
    }

    static async Task<IResult> Save(RequestDbContext db, PurchaseOrder order, PurchaseRequest request)
    {
        try
        {
            await db.SaveChangesAsync();
            return Results.Ok(Detail(order, request));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Request was changed concurrently; reload before retrying.");
        }
        catch (DbUpdateException)
        {
            return Conflict("Order or receipt conflicts with existing data.");
        }
    }

    static async Task<IResult> Get(Guid requestId, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.RequesterId != Actor(user) &&
            Role(user) is not (Roles.ProcurementOfficer or Roles.FinanceOfficer or Roles.Approver))
            return Forbidden();
        var order = await FindOrder(requestId, db);
        return order is null ? Missing() : Results.Ok(Detail(order, request));
    }

    static async Task<IResult> Create(Guid requestId, VersionRequest input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Missing();
        if (request.Status != RequestStatus.QuoteApproved || request.Version != input.Version ||
            request.SelectedQuotationId is null) return Conflict("An approved quotation and current version are required.");
        if (await db.PurchaseOrders.AnyAsync(x => x.RequestId == requestId))
            return Conflict("This request already has an order.");
        var quote = await db.Quotations.Include(x => x.Supplier).Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == request.SelectedQuotationId && x.RequestId == requestId);
        if (quote is null || quote.Lines.Count != request.Lines.Count) return Conflict("Selected quotation is invalid.");
        var lines = quote.Lines.Select(x => new PurchaseOrderLine {
            RequestLineId = x.RequestLineId,
            ProductName = request.Lines.Single(y => y.Id == x.RequestLineId).ProductName,
            Quantity = request.Lines.Single(y => y.Id == x.RequestLineId).Quantity,
            UnitPrice = x.UnitPrice
        }).ToList();
        var subtotal = lines.Sum(x => x.UnitPrice * x.Quantity);
        var tax = decimal.Round(subtotal * quote.TaxRate / 100, 2, MidpointRounding.AwayFromZero);
        var order = new PurchaseOrder {
            RequestId = requestId, QuotationId = quote.Id, SupplierId = quote.SupplierId,
            SupplierName = quote.Supplier.Name, Currency = quote.Currency, Lines = lines,
            Subtotal = subtotal, TaxAmount = tax, ShippingFee = quote.ShippingFee,
            GrandTotal = subtotal + tax + quote.ShippingFee, CreatedBy = Actor(user)
        };
        db.PurchaseOrders.Add(order);
        request.Status = RequestStatus.Ordered;
        Record(db, request, "OrderCreated", Actor(user), RequestStatus.QuoteApproved,
            new { order.Id, order.QuotationId, order.GrandTotal });
        try
        {
            await db.SaveChangesAsync();
            return Results.Created($"/api/requests/{requestId}/order", Detail(order, request));
        }
        catch (DbUpdateException) { return Conflict("This request already has an order or was changed concurrently."); }
    }

    static async Task<IResult> Receive(Guid requestId, ReceiptInput input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        var order = await FindOrder(requestId, db);
        if (request is null || order is null) return Missing();
        if (request.Status is not (RequestStatus.Ordered or RequestStatus.PartiallyReceived) || request.Version != input.Version)
            return Conflict("Request state or version has changed.");
        if (input.Lines is null || input.Lines.Count == 0 ||
            input.Lines.Any(x => x.Quantity <= 0) ||
            input.Lines.Select(x => x.PurchaseOrderLineId).Distinct().Count() != input.Lines.Count)
            return Bad("Receipt lines must be unique with positive quantities.");
        var lineMap = order.Lines.ToDictionary(x => x.Id);
        var received = order.Receipts.SelectMany(x => x.Lines)
            .GroupBy(x => x.PurchaseOrderLineId).ToDictionary(x => x.Key, x => x.Sum(y => y.Quantity));
        foreach (var line in input.Lines)
        {
            if (!lineMap.TryGetValue(line.PurchaseOrderLineId, out var ordered)) return Bad("Item is not on the order.");
            var approved = request.Lines.Single(x => x.Id == ordered.RequestLineId);
            if (line.Quantity > Math.Min(ordered.Quantity, approved.Quantity) - received.GetValueOrDefault(line.PurchaseOrderLineId))
                return Conflict("Receipt exceeds ordered or approved quantity.");
        }
        var receipt = new GoodsReceipt {
            PurchaseOrderId = order.Id, RecordedBy = Actor(user),
            Lines = input.Lines.Select(x => new GoodsReceiptLine {
                PurchaseOrderLineId = x.PurchaseOrderLineId, Quantity = x.Quantity }).ToList()
        };
        order.Receipts.Add(receipt);
        db.GoodsReceipts.Add(receipt);
        var previous = request.Status;
        request.Status = order.Lines.All(x =>
            received.GetValueOrDefault(x.Id) + input.Lines.Where(y => y.PurchaseOrderLineId == x.Id).Sum(y => y.Quantity) == x.Quantity)
            ? RequestStatus.Received : RequestStatus.PartiallyReceived;
        Record(db, request, "GoodsReceived", Actor(user), previous,
            new { receipt.Id, receipt.Lines, request.Status });
        return await Save(db, order, request);
    }

    static async Task<IResult> SignHandover(Guid requestId, NoteInput input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        var order = await FindOrder(requestId, db);
        if (request is null || order is null) return Missing();
        if (request.Status != RequestStatus.Received || request.Version != input.Version || order.Handover is not null)
            return Conflict("Full receipt and a current version are required.");
        if (input.Note?.Length > 1000) return Bad("Note is too long.");
        order.Handover = new Handover { PurchaseOrderId = order.Id, SignedBy = Actor(user), Note = input.Note?.Trim() ?? "" };
        Record(db, request, "HandoverSigned", Actor(user), request.Status, new { order.Id });
        return await Save(db, order, request);
    }

    static async Task<IResult> TransferDocuments(Guid requestId, NoteInput input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        var order = await FindOrder(requestId, db);
        if (request is null || order is null) return Missing();
        if (request.Status != RequestStatus.Received || request.Version != input.Version ||
            order.Handover is null || order.DocumentTransfer is not null)
            return Conflict("Signed handover and a current version are required.");
        if (input.Note?.Length > 1000) return Bad("Note is too long.");
        order.DocumentTransfer = new DocumentTransfer {
            PurchaseOrderId = order.Id, TransferredBy = Actor(user), Note = input.Note?.Trim() ?? "" };
        Record(db, request, "DocumentsTransferred", Actor(user), request.Status, new { order.Id });
        return await Save(db, order, request);
    }

    static async Task<IResult> Close(Guid requestId, VersionRequest input, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        var order = await FindOrder(requestId, db);
        if (request is null || order is null) return Missing();
        if (request.Status != RequestStatus.Received || request.Version != input.Version ||
            order.Handover is null || order.DocumentTransfer is null ||
            order.Lines.Any(x => order.Receipts.SelectMany(r => r.Lines)
                .Where(y => y.PurchaseOrderLineId == x.Id).Sum(y => y.Quantity) != x.Quantity))
            return Conflict("Full receipt, signed handover, and document transfer are required.");
        request.Status = RequestStatus.Closed;
        Record(db, request, "Closed", Actor(user), RequestStatus.Received, new { order.Id });
        return await Save(db, order, request);
    }
}

public sealed record ReceiptLineInput(Guid PurchaseOrderLineId, int Quantity);
public sealed record ReceiptInput(List<ReceiptLineInput>? Lines, int Version);
public sealed record NoteInput(string? Note, int Version);
