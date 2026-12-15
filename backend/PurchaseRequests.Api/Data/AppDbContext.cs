using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Entities;

namespace PurchaseRequests.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<ApprovalLimit> ApprovalLimits => Set<ApprovalLimit>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<RequestRevision> RequestRevisions => Set<RequestRevision>();
    public DbSet<RequestLine> RequestLines => Set<RequestLine>();
    public DbSet<RequestStatusHistory> RequestStatusHistories => Set<RequestStatusHistory>();
    public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationLine> QuotationLines => Set<QuotationLine>();
    public DbSet<BudgetConfirmation> BudgetConfirmations => Set<BudgetConfirmation>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptLine> ReceiptLines => Set<ReceiptLine>();
    public DbSet<Handover> Handovers => Set<Handover>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired();
            entity.Property(e => e.Name).IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired();
            entity.Property(e => e.Name).IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired();
            entity.Property(e => e.FullName).IsRequired();
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.HasIndex(e => e.Email).IsUnique();

            entity.HasOne(e => e.Department)
                  .WithMany(d => d.Users)
                  .HasForeignKey(e => e.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId });

            entity.HasOne(e => e.User)
                  .WithMany(u => u.UserRoles)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Role)
                  .WithMany(r => r.UserRoles)
                  .HasForeignKey(e => e.RoleId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApprovalLimit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MaxAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).IsRequired();
            entity.Property(e => e.EffectiveFrom).HasColumnType("date");
            entity.Property(e => e.EffectiveTo).HasColumnType("date");

            entity.HasOne(e => e.Role)
                  .WithMany(r => r.ApprovalLimits)
                  .HasForeignKey(e => e.RoleId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Budget>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BudgetMonth).HasColumnType("date");
            entity.Property(e => e.Amount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).IsRequired();

            entity.HasOne(e => e.Department)
                  .WithMany(d => d.Budgets)
                  .HasForeignKey(e => e.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.Property(e => e.Unit).IsRequired();

            entity.HasOne(e => e.Category)
                  .WithMany(c => c.Products)
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.Property(e => e.TaxCode).IsRequired();
            entity.Property(e => e.ContactEmail).IsRequired();
            entity.Property(e => e.Phone).IsRequired();
            entity.HasIndex(e => e.TaxCode).IsUnique();
        });

        modelBuilder.Entity<Request>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RequestNo).IsRequired();
            entity.Property(e => e.CurrentStatus).IsRequired();
            entity.HasIndex(e => e.RequestNo).IsUnique();

            entity.HasOne(e => e.Department)
                  .WithMany(d => d.Requests)
                  .HasForeignKey(e => e.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Creator)
                  .WithMany(u => u.CreatedRequests)
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RequestRevision>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SubmittedAt).HasColumnType("timestamptz");
            entity.HasIndex(e => new { e.RequestId, e.RevisionNo }).IsUnique();

            entity.HasOne(e => e.Request)
                  .WithMany(r => r.Revisions)
                  .HasForeignKey(e => e.RequestId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RequestLine>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ItemName).IsRequired();
            entity.Property(e => e.Unit).IsRequired();

            entity.HasOne(e => e.RequestRevision)
                  .WithMany(rr => rr.Lines)
                  .HasForeignKey(e => e.RequestRevisionId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Product)
                  .WithMany(p => p.RequestLines)
                  .HasForeignKey(e => e.ProductId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Category)
                  .WithMany(c => c.RequestLines)
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RequestStatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FromStatus).IsRequired();
            entity.Property(e => e.ToStatus).IsRequired();
            entity.Property(e => e.ChangedAt).HasColumnType("timestamptz");

            entity.HasOne(e => e.Request)
                  .WithMany(r => r.StatusHistories)
                  .HasForeignKey(e => e.RequestId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.RequestRevision)
                  .WithMany(rr => rr.StatusHistories)
                  .HasForeignKey(e => e.RequestRevisionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ChangedByUser)
                  .WithMany(u => u.StatusHistories)
                  .HasForeignKey(e => e.ChangedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApprovalStep>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StepType).IsRequired();
            entity.Property(e => e.Decision).IsRequired();
            entity.Property(e => e.DecidedAt).HasColumnType("timestamptz");

            entity.HasOne(e => e.RequestRevision)
                  .WithMany(rr => rr.ApprovalSteps)
                  .HasForeignKey(e => e.RequestRevisionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Quotation)
                  .WithMany(q => q.ApprovalSteps)
                  .HasForeignKey(e => e.QuotationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.DecidedByUser)
                  .WithMany(u => u.ApprovalSteps)
                  .HasForeignKey(e => e.DecidedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Quotation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SupplierRef).IsRequired();
            entity.Property(e => e.Source).IsRequired();
            entity.Property(e => e.ValidUntil).HasColumnType("date");
            entity.Property(e => e.Currency).IsRequired();
            entity.Property(e => e.ShippingFee).HasColumnType("numeric(18,2)");
            entity.Property(e => e.TotalAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.CommittedDeliveryDate).HasColumnType("date");
            entity.Property(e => e.Status).IsRequired();

            entity.HasOne(e => e.RequestRevision)
                  .WithMany(rr => rr.Quotations)
                  .HasForeignKey(e => e.RequestRevisionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Supplier)
                  .WithMany(s => s.Quotations)
                  .HasForeignKey(e => e.SupplierId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuotationLine>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,2)");
            entity.Property(e => e.TaxAmount).HasColumnType("numeric(18,2)");

            entity.HasOne(e => e.Quotation)
                  .WithMany(q => q.Lines)
                  .HasForeignKey(e => e.QuotationId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.RequestLine)
                  .WithMany(rl => rl.QuotationLines)
                  .HasForeignKey(e => e.RequestLineId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BudgetConfirmation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CheckedAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.AvailableAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Result).IsRequired();
            entity.Property(e => e.ConfirmedAt).HasColumnType("timestamptz");

            entity.HasOne(e => e.Budget)
                  .WithMany(b => b.Confirmations)
                  .HasForeignKey(e => e.BudgetId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Quotation)
                  .WithMany(q => q.BudgetConfirmations)
                  .HasForeignKey(e => e.QuotationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ConfirmedByUser)
                  .WithMany(u => u.BudgetConfirmations)
                  .HasForeignKey(e => e.ConfirmedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PoNo).IsRequired();
            entity.Property(e => e.Currency).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.OrderedAt).HasColumnType("timestamptz");

            entity.HasIndex(e => e.PoNo).IsUnique();
            entity.HasIndex(e => e.RequestId).IsUnique();
            entity.HasIndex(e => e.QuotationId).IsUnique();

            entity.HasOne(e => e.Request)
                  .WithOne(r => r.PurchaseOrder)
                  .HasForeignKey<PurchaseOrder>(e => e.RequestId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Quotation)
                  .WithOne(q => q.PurchaseOrder)
                  .HasForeignKey<PurchaseOrder>(e => e.QuotationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Supplier)
                  .WithMany(s => s.PurchaseOrders)
                  .HasForeignKey(e => e.SupplierId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,2)");

            entity.HasOne(e => e.PurchaseOrder)
                  .WithMany(po => po.Lines)
                  .HasForeignKey(e => e.PurchaseOrderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.QuotationLine)
                  .WithOne(ql => ql.OrderLine)
                  .HasForeignKey<OrderLine>(e => e.QuotationLineId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Receipt>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ReceivedDate).HasColumnType("date");

            entity.HasOne(e => e.PurchaseOrder)
                  .WithMany(po => po.Receipts)
                  .HasForeignKey(e => e.PurchaseOrderId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReceivedByUser)
                  .WithMany(u => u.Receipts)
                  .HasForeignKey(e => e.ReceivedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReceiptLine>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable(t => t.HasCheckConstraint("ck_receipt_line_accepted_qty_positive", "accepted_qty > 0"));

            entity.HasOne(e => e.Receipt)
                  .WithMany(r => r.Lines)
                  .HasForeignKey(e => e.ReceiptId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.OrderLine)
                  .WithMany(ol => ol.ReceiptLines)
                  .HasForeignKey(e => e.OrderLineId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Handover>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SignedAt).HasColumnType("timestamptz");
            entity.Property(e => e.DocumentsForwardedAt).HasColumnType("timestamptz");
            entity.HasIndex(e => e.PurchaseOrderId).IsUnique();

            entity.HasOne(e => e.PurchaseOrder)
                  .WithOne(po => po.Handover)
                  .HasForeignKey<Handover>(e => e.PurchaseOrderId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.SignedByUser)
                  .WithMany(u => u.Handovers)
                  .HasForeignKey(e => e.SignedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityType).IsRequired();
            entity.Property(e => e.Action).IsRequired();
            entity.Property(e => e.OldValues).HasColumnType("jsonb");
            entity.Property(e => e.NewValues).HasColumnType("jsonb");
            entity.Property(e => e.OccurredAt).HasColumnType("timestamptz");

            // Tham chiếu mềm tới entity_id theo ERD (không tạo FK ràng buộc cứng)
            entity.HasOne(e => e.Actor)
                  .WithMany(u => u.AuditLogs)
                  .HasForeignKey(e => e.ActorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
