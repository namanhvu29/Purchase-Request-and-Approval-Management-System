using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Entities;

namespace PurchaseRequests.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, string? demoPassword = null, CancellationToken cancellationToken = default)
    {
        // [Giả định] Mốc thời gian cố định giúp seed idempotent qua nhiều lần chạy
        var seedTimestamp = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var seedDate = new DateOnly(2026, 12, 1);

        // 1. Seed 1 phòng ban [Giả định]
        var dept = await db.Departments
            .FirstOrDefaultAsync(d => d.Code == "DEPT-GENERAL", cancellationToken);

        if (dept is null)
        {
            dept = new Department
            {
                Code = "DEPT-GENERAL",
                Name = "[Giả định] Phòng Hành chính - Tổng hợp",
                IsActive = true
            };
            db.Departments.Add(dept);
            await db.SaveChangesAsync(cancellationToken);
        }

        // 2. Seed 5 vai trò [Giả định] mã vai trò và tên hiển thị nếu chưa chốt chính thức
        var roleDefinitions = new[]
        {
            ("REQUESTER", "[Giả định] Nhân viên đề xuất"),
            ("APPROVER", "[Giả định] Người phê duyệt"),
            ("BUYER", "[Giả định] Nhân viên mua hàng"),
            ("FINANCE", "[Giả định] Nhân viên tài chính"),
            ("ADMIN", "[Giả định] Quản trị hệ thống")
        };

        var rolesByCode = new Dictionary<string, Role>(StringComparer.OrdinalIgnoreCase);
        foreach (var (code, name) in roleDefinitions)
        {
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Code == code, cancellationToken);
            if (role is null)
            {
                role = new Role
                {
                    Code = code,
                    Name = name
                };
                db.Roles.Add(role);
                await db.SaveChangesAsync(cancellationToken);
            }
            rolesByCode[code] = role;
        }

        // 3. Seed danh mục văn phòng phẩm & sản phẩm mẫu [Giả định]
        var stationeryCategory = await db.Categories
            .FirstOrDefaultAsync(c => c.Name == "[Giả định] Văn phòng phẩm", cancellationToken);

        if (stationeryCategory is null)
        {
            stationeryCategory = new Category
            {
                Name = "[Giả định] Văn phòng phẩm",
                IsActive = true
            };
            db.Categories.Add(stationeryCategory);
            await db.SaveChangesAsync(cancellationToken);
        }

        var productDefinitions = new[]
        {
            ("[Giả định] Giấy in A4 Double A 80gsm", "Ream"),
            ("[Giả định] Bút bi mực xanh", "Cây"),
            ("[Giả định] File càng cua A4", "Cái")
        };

        foreach (var (productName, unit) in productDefinitions)
        {
            var exists = await db.Products.AnyAsync(
                p => p.CategoryId == stationeryCategory.Id && p.Name == productName,
                cancellationToken);

            if (!exists)
            {
                db.Products.Add(new Product
                {
                    CategoryId = stationeryCategory.Id,
                    Name = productName,
                    Unit = unit,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        // 4. Seed 5 nhà cung cấp, trong đó có 1 nhà cung cấp ngừng hoạt động (IsActive = false) [Giả định]
        var supplierDefinitions = new[]
        {
            ("0101000001", "[Giả định] Công ty TNHH Văn phòng phẩm Ánh Dương", "contact1@example.local", "0900000001", true),
            ("0101000002", "[Giả định] Công ty CP Thiết bị Văn phòng Miền Bắc", "contact2@example.local", "0900000002", true),
            ("0101000003", "[Giả định] Nhà sách & Dụng cụ học tập Việt", "contact3@example.local", "0900000003", true),
            ("0101000004", "[Giả định] Công ty TNHH Thương mại Bách Hóa Xanh Văn Phòng", "contact4@example.local", "0900000004", true),
            ("0101000005", "[Giả định] NCC Ngừng Hợp Tác (Inactive)", "inactive@example.local", "0900000005", false)
        };

        foreach (var (taxCode, name, email, phone, isActive) in supplierDefinitions)
        {
            var existingSupplier = await db.Suppliers
                .FirstOrDefaultAsync(s => s.TaxCode == taxCode, cancellationToken);

            if (existingSupplier is null)
            {
                db.Suppliers.Add(new Supplier
                {
                    TaxCode = taxCode,
                    Name = name,
                    ContactEmail = email,
                    Phone = phone,
                    IsActive = isActive
                });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        // 5. Seed 5 tài khoản demo & gán vai trò [Giả định]
        var defaultPassword = string.IsNullOrWhiteSpace(demoPassword) ? "DevDemo@123456!" : demoPassword;
        var userDefinitions = new[]
        {
            ("requester.demo@ssi03.local", "[Giả định] Demo Requester", "REQUESTER"),
            ("approver.demo@ssi03.local", "[Giả định] Demo Approver", "APPROVER"),
            ("buyer.demo@ssi03.local", "[Giả định] Demo Buyer", "BUYER"),
            ("finance.demo@ssi03.local", "[Giả định] Demo Finance", "FINANCE"),
            ("admin.demo@ssi03.local", "[Giả định] Demo Admin", "ADMIN")
        };

        foreach (var (email, fullName, roleCode) in userDefinitions)
        {
            var user = await db.AppUsers
                .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

            if (user is null)
            {
                user = new AppUser
                {
                    DepartmentId = dept.Id,
                    Email = email,
                    FullName = fullName,
                    PasswordHash = HashPbkdf2(defaultPassword),
                    IsActive = true
                };
                db.AppUsers.Add(user);
                await db.SaveChangesAsync(cancellationToken);
            }

            if (rolesByCode.TryGetValue(roleCode, out var role))
            {
                var hasRole = await db.UserRoles.AnyAsync(
                    ur => ur.UserId == user.Id && ur.RoleId == role.Id,
                    cancellationToken);

                if (!hasRole)
                {
                    db.UserRoles.Add(new UserRole
                    {
                        UserId = user.Id,
                        RoleId = role.Id
                    });
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
        }

        // [Giả định] Ngân sách tháng mẫu cho phòng ban để phục vụ kiểm thử đối chiếu ngân sách
        var hasBudget = await db.Budgets.AnyAsync(
            b => b.DepartmentId == dept.Id && b.BudgetMonth == seedDate,
            cancellationToken);

        if (!hasBudget)
        {
            db.Budgets.Add(new Budget
            {
                DepartmentId = dept.Id,
                BudgetMonth = seedDate,
                Amount = 100_000_000.00m,
                Currency = "VND"
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        _ = seedTimestamp;

        // [Giả định] Hạn mức phê duyệt mẫu theo vai trò nếu chưa chốt bảng hạn mức chính thức
        if (rolesByCode.TryGetValue("APPROVER", out var approverRole))
        {
            var hasApproverLimit = await db.ApprovalLimits.AnyAsync(
                al => al.RoleId == approverRole.Id && al.EffectiveFrom == seedDate,
                cancellationToken);

            if (!hasApproverLimit)
            {
                db.ApprovalLimits.Add(new ApprovalLimit
                {
                    RoleId = approverRole.Id,
                    MaxAmount = 50_000_000.00m,
                    Currency = "VND",
                    EffectiveFrom = seedDate,
                    EffectiveTo = null
                });
                await db.SaveChangesAsync(cancellationToken);
            }
        }


    }



    // [Giả định] Thuật toán băm PBKDF2 nội bộ cho dữ liệu seed demo nếu chưa dùng chung helper của Auth.cs
    private static string HashPbkdf2(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            100_000,
            HashAlgorithmName.SHA256,
            32);

        return $"PBKDF2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
}
