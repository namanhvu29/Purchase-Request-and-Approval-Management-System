using Microsoft.EntityFrameworkCore;

namespace PurchaseRequests.Api.Requests;

public enum RequestStatus { Draft, Submitted, Returned, NeedApproved, QuotationSubmitted, QuotationReturned, Rejected, QuoteApproved, Ordered, PartiallyReceived, Received, Closed }

public sealed class AppUser
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int AuthVersion { get; set; } = 1;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PurchaseRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string RequesterId { get; set; } = "";
    public string Reason { get; set; } = "";
    /// <summary>Danh mục của cả đề xuất; null chỉ với đề xuất tạo trước khi có danh mục.</summary>
    public string? CategoryCode { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Draft;
    public int Version { get; set; } = 1;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<RequestLine> Lines { get; set; } = [];
    public List<RequestHistory> History { get; set; } = [];
    public Guid? SelectedQuotationId { get; set; }
    public List<Quotation> Quotations { get; set; } = [];
}

public sealed class RequestLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public string ProductName { get; set; } = "";
    /// <summary>Mặt hàng có sẵn trong danh mục; null nghĩa là hàng Other do Requester tự nhập.</summary>
    public int? CatalogItemId { get; set; }
    public int Quantity { get; set; }
}

public sealed class RequestHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public string Action { get; set; } = "";
    public string ActorId { get; set; } = "";
    public RequestStatus? FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }
    public string? Reason { get; set; }
    public int Version { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
    public string SnapshotJson { get; set; } = "";
}

public sealed class Supplier
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? ContactEmail { get; set; }
    /// <summary>Mỗi nhà cung cấp thuộc đúng một danh mục.</summary>
    public string CategoryCode { get; set; } = ProductCatalog.OtherCode;
}

public sealed class Quotation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public string Currency { get; set; } = "VND";
    public DateOnly ValidUntil { get; set; }
    public int LeadTimeDays { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TaxRate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<QuotationLine> Lines { get; set; } = [];
}

public sealed class QuotationLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid QuotationId { get; set; }
    public Guid RequestLineId { get; set; }
    public decimal UnitPrice { get; set; }
}

// DB-02 owns the eventual budget/limit model; these records are the explicit
// approval evidence used by BE-03 until the shared model is integrated.
public sealed class QuoteFinancialCheck
{
    public Guid RequestId { get; set; }
    public Guid QuotationId { get; set; }
    public string ConfirmedBy { get; set; } = "";
    public decimal AvailableBudget { get; set; }
    public decimal ApprovalLimit { get; set; }
    public DateTime ConfirmedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MonthlyBudget
{
    public int MonthKey { get; set; }
    public decimal AvailableAmount { get; set; }
}

public sealed class ApprovalLimit
{
    public string ApproverId { get; set; } = "";
    public decimal MaximumAmount { get; set; }
}

public sealed class PurchaseOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid QuotationId { get; set; }
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = "";
    public string Currency { get; set; } = "VND";
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal GrandTotal { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<PurchaseOrderLine> Lines { get; set; } = [];
    public List<GoodsReceipt> Receipts { get; set; } = [];
    public Handover? Handover { get; set; }
    public DocumentTransfer? DocumentTransfer { get; set; }
}

public sealed class PurchaseOrderLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PurchaseOrderId { get; set; }
    public Guid RequestLineId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class GoodsReceipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PurchaseOrderId { get; set; }
    public string RecordedBy { get; set; } = "";
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public List<GoodsReceiptLine> Lines { get; set; } = [];
}

public sealed class GoodsReceiptLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GoodsReceiptId { get; set; }
    public Guid PurchaseOrderLineId { get; set; }
    public int Quantity { get; set; }
}

public sealed class Handover
{
    public Guid PurchaseOrderId { get; set; }
    public string SignedBy { get; set; } = "";
    public DateTime SignedAtUtc { get; set; } = DateTime.UtcNow;
    public string Note { get; set; } = "";
}

public sealed class DocumentTransfer
{
    public Guid PurchaseOrderId { get; set; }
    public string TransferredBy { get; set; } = "";
    public DateTime TransferredAtUtc { get; set; } = DateTime.UtcNow;
    public string Note { get; set; } = "";
}

public sealed class RequestDbContext(DbContextOptions<RequestDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<PurchaseRequest> Requests => Set<PurchaseRequest>();
    public DbSet<RequestLine> RequestLines => Set<RequestLine>();
    public DbSet<RequestHistory> RequestHistory => Set<RequestHistory>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationLine> QuotationLines => Set<QuotationLine>();
    public DbSet<QuoteFinancialCheck> QuoteFinancialChecks => Set<QuoteFinancialCheck>();
    public DbSet<MonthlyBudget> MonthlyBudgets => Set<MonthlyBudget>();
    public DbSet<ApprovalLimit> ApprovalLimits => Set<ApprovalLimit>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<Handover> Handovers => Set<Handover>();
    public DbSet<DocumentTransfer> DocumentTransfers => Set<DocumentTransfer>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>(entity =>
        {
            entity.ToTable("app_users");
            entity.HasKey(x => x.Username);
            entity.Property(x => x.Username).HasMaxLength(100);
            entity.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            entity.Property(x => x.AuthVersion).IsConcurrencyToken();
        });
        model.Entity<PurchaseRequest>(entity =>
        {
            entity.ToTable("purchase_requests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RequesterId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.RequesterId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.History).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Quotations).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(x => x.CategoryCode).HasMaxLength(30);
            entity.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryCode).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ProductCategory>(entity =>
        {
            entity.ToTable("product_categories"); entity.HasKey(x => x.Code);
            entity.Property(x => x.Code).HasMaxLength(30);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.HasData(ProductCatalog.Categories);
        });
        model.Entity<CatalogItem>(entity =>
        {
            entity.ToTable("catalog_items"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.CategoryCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => new { x.CategoryCode, x.Name }).IsUnique();
            entity.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryCode).OnDelete(DeleteBehavior.Restrict);
            entity.HasData(ProductCatalog.Items);
        });
        model.Entity<RequestLine>(entity =>
        {
            entity.ToTable("request_lines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => x.RequestId);
            entity.HasOne<CatalogItem>().WithMany().HasForeignKey(x => x.CatalogItemId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RequestHistory>(entity =>
        {
            entity.ToTable("request_history");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ActorId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Reason).HasMaxLength(1000);
            entity.Property(x => x.SnapshotJson).IsRequired();
            entity.HasIndex(x => new { x.RequestId, x.AtUtc });
        });
        model.Entity<Supplier>(entity =>
        {
            entity.ToTable("suppliers"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.ContactEmail).HasMaxLength(200);
            entity.Property(x => x.CategoryCode).HasMaxLength(30).IsRequired();
            entity.HasIndex(x => x.CategoryCode);
            entity.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryCode).OnDelete(DeleteBehavior.Restrict);
            entity.HasData(ProductCatalog.Suppliers);
        });
        model.Entity<Quotation>(entity =>
        {
            entity.ToTable("quotations"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ShippingFee).HasPrecision(18, 2);
            entity.Property(x => x.TaxRate).HasPrecision(5, 2);
            entity.HasIndex(x => new { x.RequestId, x.SupplierId }).IsUnique();
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<QuotationLine>(entity =>
        {
            entity.ToTable("quotation_lines"); entity.HasKey(x => x.Id);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.QuotationId, x.RequestLineId }).IsUnique();
            entity.HasOne<RequestLine>().WithMany().HasForeignKey(x => x.RequestLineId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<QuoteFinancialCheck>(entity =>
        {
            entity.ToTable("quote_financial_checks"); entity.HasKey(x => x.RequestId);
            entity.Property(x => x.ConfirmedBy).HasMaxLength(100).IsRequired();
            entity.Property(x => x.AvailableBudget).HasPrecision(18, 2);
            entity.Property(x => x.ApprovalLimit).HasPrecision(18, 2);
            entity.HasOne<Quotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<MonthlyBudget>(entity =>
        {
            entity.ToTable("monthly_budgets"); entity.HasKey(x => x.MonthKey);
            entity.Property(x => x.AvailableAmount).HasPrecision(18, 2);
        });
        model.Entity<ApprovalLimit>(entity =>
        {
            entity.ToTable("approval_limits"); entity.HasKey(x => x.ApproverId);
            entity.Property(x => x.ApproverId).HasMaxLength(100);
            entity.Property(x => x.MaximumAmount).HasPrecision(18, 2);
        });
        model.Entity<PurchaseOrder>(entity =>
        {
            entity.ToTable("purchase_orders"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.RequestId).IsUnique();
            entity.HasOne<PurchaseRequest>().WithOne().HasForeignKey<PurchaseOrder>(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Quotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.SupplierName).HasMaxLength(200);
            entity.Property(x => x.Currency).HasMaxLength(3);
            entity.Property(x => x.CreatedBy).HasMaxLength(100);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.ShippingFee).HasPrecision(18, 2);
            entity.Property(x => x.GrandTotal).HasPrecision(18, 2);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PurchaseOrderId);
            entity.HasMany(x => x.Receipts).WithOne().HasForeignKey(x => x.PurchaseOrderId);
            entity.HasOne(x => x.Handover).WithOne().HasForeignKey<Handover>(x => x.PurchaseOrderId);
            entity.HasOne(x => x.DocumentTransfer).WithOne().HasForeignKey<DocumentTransfer>(x => x.PurchaseOrderId);
        });
        model.Entity<PurchaseOrderLine>(entity =>
        {
            entity.ToTable("purchase_order_lines"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.PurchaseOrderId, x.RequestLineId }).IsUnique();
            entity.Property(x => x.ProductName).HasMaxLength(200);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
        });
        model.Entity<GoodsReceipt>(entity =>
        {
            entity.ToTable("goods_receipts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.RecordedBy).HasMaxLength(100);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.GoodsReceiptId);
        });
        model.Entity<GoodsReceiptLine>(entity =>
        {
            entity.ToTable("goods_receipt_lines"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.GoodsReceiptId, x.PurchaseOrderLineId }).IsUnique();
        });
        model.Entity<Handover>(entity =>
        {
            entity.ToTable("handovers"); entity.HasKey(x => x.PurchaseOrderId);
            entity.Property(x => x.SignedBy).HasMaxLength(100);
            entity.Property(x => x.Note).HasMaxLength(1000);
        });
        model.Entity<DocumentTransfer>(entity =>
        {
            entity.ToTable("document_transfers"); entity.HasKey(x => x.PurchaseOrderId);
            entity.Property(x => x.TransferredBy).HasMaxLength(100);
            entity.Property(x => x.Note).HasMaxLength(1000);
        });
    }
}
