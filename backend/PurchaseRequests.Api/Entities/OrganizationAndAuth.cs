namespace PurchaseRequests.Api.Entities;

public class Department
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    // [Giả định] Tên phòng ban cụ thể chưa chốt trong đề/tài liệu
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<Budget> Budgets { get; set; } = new List<Budget>();
    public ICollection<Request> Requests { get; set; } = new List<Request>();
}

public class Role
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<ApprovalLimit> ApprovalLimits { get; set; } = new List<ApprovalLimit>();
}

public class AppUser
{
    public long Id { get; set; }
    public long DepartmentId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    // [Giả định] Phương thức đăng nhập / lưu mật khẩu chưa chốt
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Department Department { get; set; } = null!;
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<Request> CreatedRequests { get; set; } = new List<Request>();
    public ICollection<RequestStatusHistory> StatusHistories { get; set; } = new List<RequestStatusHistory>();
    public ICollection<ApprovalStep> ApprovalSteps { get; set; } = new List<ApprovalStep>();
    public ICollection<BudgetConfirmation> BudgetConfirmations { get; set; } = new List<BudgetConfirmation>();
    public ICollection<Receipt> Receipts { get; set; } = new List<Receipt>();
    public ICollection<Handover> Handovers { get; set; } = new List<Handover>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}

public class UserRole
{
    public long UserId { get; set; }
    public long RoleId { get; set; }

    public AppUser User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

public class ApprovalLimit
{
    public long Id { get; set; }
    public long RoleId { get; set; }
    public decimal MaxAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    public Role Role { get; set; } = null!;
}
