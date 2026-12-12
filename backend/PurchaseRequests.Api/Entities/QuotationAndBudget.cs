namespace PurchaseRequests.Api.Entities;

public class Quotation
{
    public long Id { get; set; }
    public long RequestRevisionId { get; set; }
    public long SupplierId { get; set; }
    public string SupplierRef { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateOnly ValidUntil { get; set; }
    public string Currency { get; set; } = "VND";
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }
    public DateOnly CommittedDeliveryDate { get; set; }
    public string Status { get; set; } = string.Empty;

    public RequestRevision RequestRevision { get; set; } = null!;
    public Supplier Supplier { get; set; } = null!;
    public ICollection<QuotationLine> Lines { get; set; } = new List<QuotationLine>();
    public ICollection<ApprovalStep> ApprovalSteps { get; set; } = new List<ApprovalStep>();
    public ICollection<BudgetConfirmation> BudgetConfirmations { get; set; } = new List<BudgetConfirmation>();
    public PurchaseOrder? PurchaseOrder { get; set; }
}

public class QuotationLine
{
    public long Id { get; set; }
    public long QuotationId { get; set; }
    public long RequestLineId { get; set; }
    public decimal UnitPrice { get; set; }
    // [Giả định] Cách phân bổ thuế/phí xuống dòng chưa chốt
    public decimal TaxAmount { get; set; }

    public Quotation Quotation { get; set; } = null!;
    public RequestLine RequestLine { get; set; } = null!;
    public OrderLine? OrderLine { get; set; }
}

public class Budget
{
    public long Id { get; set; }
    public long DepartmentId { get; set; }
    public DateOnly BudgetMonth { get; set; }
    // [Giả định] Cơ chế giữ chỗ hay trừ ngân sách ở bước nào chưa chốt
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";

    public Department Department { get; set; } = null!;
    public ICollection<BudgetConfirmation> Confirmations { get; set; } = new List<BudgetConfirmation>();
}

public class BudgetConfirmation
{
    public long Id { get; set; }
    public long BudgetId { get; set; }
    public long QuotationId { get; set; }
    public long ConfirmedBy { get; set; }
    public decimal CheckedAmount { get; set; }
    public decimal AvailableAmount { get; set; }
    public string Result { get; set; } = string.Empty;
    public DateTime ConfirmedAt { get; set; }

    public Budget Budget { get; set; } = null!;
    public Quotation Quotation { get; set; } = null!;
    public AppUser ConfirmedByUser { get; set; } = null!;
}
