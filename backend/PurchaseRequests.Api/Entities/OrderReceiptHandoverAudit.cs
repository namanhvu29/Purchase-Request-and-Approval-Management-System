namespace PurchaseRequests.Api.Entities;

public class PurchaseOrder
{
    public long Id { get; set; }
    public string PoNo { get; set; } = string.Empty;
    public long RequestId { get; set; }
    public long QuotationId { get; set; }
    public long SupplierId { get; set; }
    public string Currency { get; set; } = "VND";
    public string Status { get; set; } = string.Empty;
    public DateTime OrderedAt { get; set; }

    public Request Request { get; set; } = null!;
    public Quotation Quotation { get; set; } = null!;
    public Supplier Supplier { get; set; } = null!;
    public ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();
    public ICollection<Receipt> Receipts { get; set; } = new List<Receipt>();
    public Handover? Handover { get; set; }
}

public class OrderLine
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public long QuotationLineId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public QuotationLine QuotationLine { get; set; } = null!;
    public ICollection<ReceiptLine> ReceiptLines { get; set; } = new List<ReceiptLine>();
}

public class Receipt
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public int DeliveryNo { get; set; }
    public DateOnly ReceivedDate { get; set; }
    public long ReceivedBy { get; set; }
    public string? Note { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public AppUser ReceivedByUser { get; set; } = null!;
    public ICollection<ReceiptLine> Lines { get; set; } = new List<ReceiptLine>();
}

public class ReceiptLine
{
    public long Id { get; set; }
    public long ReceiptId { get; set; }
    public long OrderLineId { get; set; }
    public int AcceptedQty { get; set; }

    public Receipt Receipt { get; set; } = null!;
    public OrderLine OrderLine { get; set; } = null!;
}

public class Handover
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public long SignedBy { get; set; }
    public DateTime SignedAt { get; set; }
    public DateTime? DocumentsForwardedAt { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public AppUser SignedByUser { get; set; } = null!;
}

public class AuditLog
{
    public long Id { get; set; }
    public long? ActorId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public long EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public DateTime OccurredAt { get; set; }

    public AppUser? Actor { get; set; }
}
