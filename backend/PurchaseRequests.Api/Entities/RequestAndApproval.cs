namespace PurchaseRequests.Api.Entities;

public class Request
{
    public long Id { get; set; }
    public string RequestNo { get; set; } = string.Empty;
    public long DepartmentId { get; set; }
    public long CreatedBy { get; set; }
    // [Giả định] Danh sách trạng thái chính thức chưa chốt
    public string CurrentStatus { get; set; } = string.Empty;

    public Department Department { get; set; } = null!;
    public AppUser Creator { get; set; } = null!;
    public ICollection<RequestRevision> Revisions { get; set; } = new List<RequestRevision>();
    public ICollection<RequestStatusHistory> StatusHistories { get; set; } = new List<RequestStatusHistory>();
    public PurchaseOrder? PurchaseOrder { get; set; }
}

public class RequestRevision
{
    public long Id { get; set; }
    public long RequestId { get; set; }
    public int RevisionNo { get; set; }
    // [Giả định] Lý do ở mức đề xuất hay mức dòng chưa chốt
    public string? Reason { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public Request Request { get; set; } = null!;
    public ICollection<RequestLine> Lines { get; set; } = new List<RequestLine>();
    public ICollection<RequestStatusHistory> StatusHistories { get; set; } = new List<RequestStatusHistory>();
    public ICollection<ApprovalStep> ApprovalSteps { get; set; } = new List<ApprovalStep>();
    public ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();
}

public class RequestLine
{
    public long Id { get; set; }
    public long RequestRevisionId { get; set; }
    public int LineNo { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public long? ProductId { get; set; }
    public long? CategoryId { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int Quantity { get; set; }

    public RequestRevision RequestRevision { get; set; } = null!;
    public Product? Product { get; set; }
    public Category? Category { get; set; }
    public ICollection<QuotationLine> QuotationLines { get; set; } = new List<QuotationLine>();
}

public class RequestStatusHistory
{
    public long Id { get; set; }
    public long RequestId { get; set; }
    public long? RequestRevisionId { get; set; }
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public long ChangedBy { get; set; }
    public string? Note { get; set; }
    public DateTime ChangedAt { get; set; }

    public Request Request { get; set; } = null!;
    public RequestRevision? RequestRevision { get; set; }
    public AppUser ChangedByUser { get; set; } = null!;
}

public class ApprovalStep
{
    public long Id { get; set; }
    public string StepType { get; set; } = string.Empty;
    public long? RequestRevisionId { get; set; }
    public long? QuotationId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public long DecidedBy { get; set; }
    public string? Note { get; set; }
    public DateTime DecidedAt { get; set; }

    public RequestRevision? RequestRevision { get; set; }
    public Quotation? Quotation { get; set; }
    public AppUser DecidedByUser { get; set; } = null!;
}
