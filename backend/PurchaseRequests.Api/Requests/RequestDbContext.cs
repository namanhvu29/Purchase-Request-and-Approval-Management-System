using Microsoft.EntityFrameworkCore;

namespace PurchaseRequests.Api.Requests;

public enum RequestStatus { Draft, Submitted, Returned, NeedApproved, Rejected }

public sealed class PurchaseRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string RequesterId { get; set; } = "";
    public string Reason { get; set; } = "";
    public RequestStatus Status { get; set; } = RequestStatus.Draft;
    public int Version { get; set; } = 1;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<RequestLine> Lines { get; set; } = [];
    public List<RequestHistory> History { get; set; } = [];
}

public sealed class RequestLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public string ProductName { get; set; } = "";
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

public sealed class RequestDbContext(DbContextOptions<RequestDbContext> options) : DbContext(options)
{
    public DbSet<PurchaseRequest> Requests => Set<PurchaseRequest>();
    public DbSet<RequestLine> RequestLines => Set<RequestLine>();
    public DbSet<RequestHistory> RequestHistory => Set<RequestHistory>();

    protected override void OnModelCreating(ModelBuilder model)
    {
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
        });
        model.Entity<RequestLine>(entity =>
        {
            entity.ToTable("request_lines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => x.RequestId);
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
    }
}
