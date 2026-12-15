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

                // [Giả định] Dữ liệu mẫu idempotent cho PO & Biên nhận (Giao đủ / Giao thiếu) phục vụ Issue #14
        var activeSupplier = await db.Suppliers
            .FirstOrDefaultAsync(s => s.IsActive && s.TaxCode == "0101000001", cancellationToken)
            ?? await db.Suppliers.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);

        var sampleProduct = await db.Products
            .FirstOrDefaultAsync(p => p.CategoryId == stationeryCategory.Id, cancellationToken);

        var financeUser = await db.AppUsers
            .FirstOrDefaultAsync(u => u.Email == "finance.demo@ssi03.local", cancellationToken)
            ?? await db.AppUsers.FirstOrDefaultAsync(cancellationToken);

        var budget = await db.Budgets
            .FirstOrDefaultAsync(b => b.DepartmentId == dept.Id && b.BudgetMonth == seedDate, cancellationToken);

        if (activeSupplier is not null && sampleProduct is not null && financeUser is not null && budget is not null)
        {
            await SeedOrderScenarioAsync(
                db,
                deptId: dept.Id,
                creatorId: financeUser.Id,
                supplierId: activeSupplier.Id,
                productId: sampleProduct.Id,
                categoryId: stationeryCategory.Id,
                budgetId: budget.Id,
                confirmedByUserId: financeUser.Id,
                receivedByUserId: financeUser.Id,
                seedTimestamp: seedTimestamp,
                seedDate: seedDate,
                requestNo: "REQ-SEED-FULL-01",
                supplierRef: "Q-REF-FULL-01",
                poNo: "PO-SEED-FULL-01",
                orderedQty: 10,
                acceptedQtyInDelivery1: 10,
                expectedPoStatus: "Received",
                note: "[Giả định] Seed giao đủ 10/10",
                cancellationToken: cancellationToken);

            await SeedOrderScenarioAsync(
                db,
                deptId: dept.Id,
                creatorId: financeUser.Id,
                supplierId: activeSupplier.Id,
                productId: sampleProduct.Id,
                categoryId: stationeryCategory.Id,
                budgetId: budget.Id,
                confirmedByUserId: financeUser.Id,
                receivedByUserId: financeUser.Id,
                seedTimestamp: seedTimestamp,
                seedDate: seedDate,
                requestNo: "REQ-SEED-PARTIAL-01",
                supplierRef: "Q-REF-PARTIAL-01",
                poNo: "PO-SEED-PARTIAL-01",
                orderedQty: 10,
                acceptedQtyInDelivery1: 4,
                expectedPoStatus: "PartiallyReceived",
                note: "[Giả định] Seed giao thiếu 4/10",
                cancellationToken: cancellationToken);
        }

                if (activeSupplier is not null && sampleProduct is not null && financeUser is not null && budget is not null)
        {
            await SeedFoDashboardScenariosAsync(
                db,
                deptId: dept.Id,
                creatorId: financeUser.Id,
                supplierId: activeSupplier.Id,
                productId: sampleProduct.Id,
                categoryId: stationeryCategory.Id,
                budgetId: budget.Id,
                confirmedByUserId: financeUser.Id,
                receivedByUserId: financeUser.Id,
                seedTimestamp: seedTimestamp,
                seedDate: seedDate,
                cancellationToken: cancellationToken);
        }

    }


        private static async Task SeedOrderScenarioAsync(
        AppDbContext db,
        long deptId,
        long creatorId,
        long supplierId,
        long productId,
        long categoryId,
        long budgetId,
        long confirmedByUserId,
        long receivedByUserId,
        DateTime seedTimestamp,
        DateOnly seedDate,
        string requestNo,
        string supplierRef,
        string poNo,
        int orderedQty,
        int acceptedQtyInDelivery1,
        string expectedPoStatus,
        string note,
        CancellationToken cancellationToken)
    {
        var request = await db.Requests
            .FirstOrDefaultAsync(r => r.RequestNo == requestNo, cancellationToken);

        if (request is null)
        {
            request = new Request
            {
                RequestNo = requestNo,
                DepartmentId = deptId,
                CreatedBy = creatorId,
                CurrentStatus = expectedPoStatus
            };
            db.Requests.Add(request);
            await db.SaveChangesAsync(cancellationToken);
        }

        var revision = await db.RequestRevisions
            .FirstOrDefaultAsync(rr => rr.RequestId == request.Id && rr.RevisionNo == 1, cancellationToken);

        if (revision is null)
        {
            revision = new RequestRevision
            {
                RequestId = request.Id,
                RevisionNo = 1,
                Reason = note,
                SubmittedAt = seedTimestamp
            };
            db.RequestRevisions.Add(revision);
            await db.SaveChangesAsync(cancellationToken);
        }

        var requestLine = await db.RequestLines
            .FirstOrDefaultAsync(rl => rl.RequestRevisionId == revision.Id && rl.LineNo == 1, cancellationToken);

        if (requestLine is null)
        {
            requestLine = new RequestLine
            {
                RequestRevisionId = revision.Id,
                LineNo = 1,
                ItemName = "[Giả định] Giấy in A4 Double A 80gsm",
                ProductId = productId,
                CategoryId = categoryId,
                Unit = "Ream",
                Quantity = orderedQty
            };
            db.RequestLines.Add(requestLine);
            await db.SaveChangesAsync(cancellationToken);
        }

        var quotation = await db.Quotations
            .FirstOrDefaultAsync(q => q.RequestRevisionId == revision.Id && q.SupplierRef == supplierRef, cancellationToken);

        var unitPrice = 50_000.00m;
        var lineTotal = unitPrice * orderedQty;

        if (quotation is null)
        {
            quotation = new Quotation
            {
                RequestRevisionId = revision.Id,
                SupplierId = supplierId,
                SupplierRef = supplierRef,
                Source = "Seed",
                ValidUntil = seedDate.AddDays(30),
                Currency = "VND",
                ShippingFee = 0.00m,
                TotalAmount = lineTotal,
                CommittedDeliveryDate = seedDate.AddDays(7),
                Status = "Approved"
            };
            db.Quotations.Add(quotation);
            await db.SaveChangesAsync(cancellationToken);
        }

        var quotationLine = await db.QuotationLines
            .FirstOrDefaultAsync(ql => ql.QuotationId == quotation.Id && ql.RequestLineId == requestLine.Id, cancellationToken);

        if (quotationLine is null)
        {
            quotationLine = new QuotationLine
            {
                QuotationId = quotation.Id,
                RequestLineId = requestLine.Id,
                UnitPrice = unitPrice,
                TaxAmount = 0.00m
            };
            db.QuotationLines.Add(quotationLine);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasConfirmation = await db.BudgetConfirmations
            .AnyAsync(bc => bc.BudgetId == budgetId && bc.QuotationId == quotation.Id, cancellationToken);

        if (!hasConfirmation)
        {
            db.BudgetConfirmations.Add(new BudgetConfirmation
            {
                BudgetId = budgetId,
                QuotationId = quotation.Id,
                ConfirmedBy = confirmedByUserId,
                CheckedAmount = quotation.TotalAmount,
                AvailableAmount = 100_000_000.00m,
                Result = "Approved",
                ConfirmedAt = seedTimestamp
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        var po = await db.PurchaseOrders
            .FirstOrDefaultAsync(x => x.PoNo == poNo || x.QuotationId == quotation.Id, cancellationToken);

        if (po is null)
        {
            po = new PurchaseOrder
            {
                PoNo = poNo,
                RequestId = request.Id,
                QuotationId = quotation.Id,
                SupplierId = supplierId,
                Currency = "VND",
                Status = expectedPoStatus,
                OrderedAt = seedTimestamp
            };
            db.PurchaseOrders.Add(po);
            await db.SaveChangesAsync(cancellationToken);
        }

        var orderLine = await db.OrderLines
            .FirstOrDefaultAsync(ol => ol.PurchaseOrderId == po.Id && ol.QuotationLineId == quotationLine.Id, cancellationToken);

        if (orderLine is null)
        {
            orderLine = new OrderLine
            {
                PurchaseOrderId = po.Id,
                QuotationLineId = quotationLine.Id,
                Quantity = orderedQty,
                UnitPrice = unitPrice
            };
            db.OrderLines.Add(orderLine);
            await db.SaveChangesAsync(cancellationToken);
        }

        var receipt = await db.Receipts
            .FirstOrDefaultAsync(r => r.PurchaseOrderId == po.Id && r.DeliveryNo == 1, cancellationToken);

        if (receipt is null)
        {
            receipt = new Receipt
            {
                PurchaseOrderId = po.Id,
                DeliveryNo = 1,
                ReceivedDate = seedDate,
                ReceivedBy = receivedByUserId,
                Note = note
            };
            db.Receipts.Add(receipt);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasReceiptLine = await db.ReceiptLines
            .AnyAsync(rl => rl.ReceiptId == receipt.Id && rl.OrderLineId == orderLine.Id, cancellationToken);

        if (!hasReceiptLine)
        {
            db.ReceiptLines.Add(new ReceiptLine
            {
                ReceiptId = receipt.Id,
                OrderLineId = orderLine.Id,
                AcceptedQty = acceptedQtyInDelivery1
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }



        private static async Task SeedFoDashboardScenariosAsync(
        AppDbContext db,
        long deptId,
        long creatorId,
        long supplierId,
        long productId,
        long categoryId,
        long budgetId,
        long confirmedByUserId,
        long receivedByUserId,
        DateTime seedTimestamp,
        DateOnly seedDate,
        CancellationToken cancellationToken)
    {
        // Case A: Đề xuất chưa có báo giá -> tính số lượng đề xuất, không có giá trị tiền (null khi tổng hợp)
        var unquotedReq = await db.Requests
            .FirstOrDefaultAsync(r => r.RequestNo == "REQ-SEED-UNQUOTED-01", cancellationToken);

        if (unquotedReq is null)
        {
            unquotedReq = new Request
            {
                RequestNo = "REQ-SEED-UNQUOTED-01",
                DepartmentId = deptId,
                CreatedBy = creatorId,
                CurrentStatus = "Submitted"
            };
            db.Requests.Add(unquotedReq);
            await db.SaveChangesAsync(cancellationToken);
        }

        var unquotedRev = await db.RequestRevisions
            .FirstOrDefaultAsync(rr => rr.RequestId == unquotedReq.Id && rr.RevisionNo == 1, cancellationToken);

        if (unquotedRev is null)
        {
            unquotedRev = new RequestRevision
            {
                RequestId = unquotedReq.Id,
                RevisionNo = 1,
                Reason = "[Giả định] Đề xuất chưa có báo giá",
                SubmittedAt = seedTimestamp
            };
            db.RequestRevisions.Add(unquotedRev);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasUnquotedLine = await db.RequestLines
            .AnyAsync(rl => rl.RequestRevisionId == unquotedRev.Id && rl.LineNo == 1, cancellationToken);

        if (!hasUnquotedLine)
        {
            db.RequestLines.Add(new RequestLine
            {
                RequestRevisionId = unquotedRev.Id,
                LineNo = 1,
                ItemName = "[Giả định] Bút bi thiên long (chưa có báo giá)",
                ProductId = productId,
                CategoryId = categoryId,
                Unit = "Box",
                Quantity = 5
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        // Case B: Đề xuất / báo giá bị trả lại hoặc từ chối
        var rejectedReq = await db.Requests
            .FirstOrDefaultAsync(r => r.RequestNo == "REQ-SEED-REJECTED-01", cancellationToken);

        if (rejectedReq is null)
        {
            rejectedReq = new Request
            {
                RequestNo = "REQ-SEED-REJECTED-01",
                DepartmentId = deptId,
                CreatedBy = creatorId,
                CurrentStatus = "Rejected"
            };
            db.Requests.Add(rejectedReq);
            await db.SaveChangesAsync(cancellationToken);
        }

        var rejectedRev = await db.RequestRevisions
            .FirstOrDefaultAsync(rr => rr.RequestId == rejectedReq.Id && rr.RevisionNo == 1, cancellationToken);

        if (rejectedRev is null)
        {
            rejectedRev = new RequestRevision
            {
                RequestId = rejectedReq.Id,
                RevisionNo = 1,
                Reason = "[Giả định] Bản ghi trả lại / từ chối",
                SubmittedAt = seedTimestamp
            };
            db.RequestRevisions.Add(rejectedRev);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasRejectedStep = await db.ApprovalSteps
            .AnyAsync(s => s.RequestRevisionId == rejectedRev.Id && s.Decision == "Rejected", cancellationToken);

        if (!hasRejectedStep)
        {
            db.ApprovalSteps.Add(new ApprovalStep
            {
                StepType = "REQUEST_APPROVAL",
                RequestRevisionId = rejectedRev.Id,
                QuotationId = null,
                Decision = "Rejected",
                DecidedBy = confirmedByUserId,
                Note = "[Giả định] Từ chối đề xuất để test báo cáo",
                DecidedAt = seedTimestamp
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        // Case C: PO có thuế / phí ship để kiểm tra phân bổ thuế & phí
        var taxShipReq = await db.Requests
            .FirstOrDefaultAsync(r => r.RequestNo == "REQ-SEED-TAXSHIP-01", cancellationToken);

        if (taxShipReq is null)
        {
            taxShipReq = new Request
            {
                RequestNo = "REQ-SEED-TAXSHIP-01",
                DepartmentId = deptId,
                CreatedBy = creatorId,
                CurrentStatus = "Issued"
            };
            db.Requests.Add(taxShipReq);
            await db.SaveChangesAsync(cancellationToken);
        }

        var taxShipRev = await db.RequestRevisions
            .FirstOrDefaultAsync(rr => rr.RequestId == taxShipReq.Id && rr.RevisionNo == 1, cancellationToken);

        if (taxShipRev is null)
        {
            taxShipRev = new RequestRevision
            {
                RequestId = taxShipReq.Id,
                RevisionNo = 1,
                Reason = "[Giả định] Có thuế & phí vận chuyển",
                SubmittedAt = seedTimestamp
            };
            db.RequestRevisions.Add(taxShipRev);
            await db.SaveChangesAsync(cancellationToken);
        }

        var taxShipReqLine = await db.RequestLines
            .FirstOrDefaultAsync(rl => rl.RequestRevisionId == taxShipRev.Id && rl.LineNo == 1, cancellationToken);

        if (taxShipReqLine is null)
        {
            taxShipReqLine = new RequestLine
            {
                RequestRevisionId = taxShipRev.Id,
                LineNo = 1,
                ItemName = "[Giả định] Mực in laser (có thuế & phí)",
                ProductId = productId,
                CategoryId = categoryId,
                Unit = "Unit",
                Quantity = 4
            };
            db.RequestLines.Add(taxShipReqLine);
            await db.SaveChangesAsync(cancellationToken);
        }

        var taxShipQuotation = await db.Quotations
            .FirstOrDefaultAsync(q => q.RequestRevisionId == taxShipRev.Id && q.SupplierRef == "Q-REF-TAXSHIP-01", cancellationToken);

        if (taxShipQuotation is null)
        {
            taxShipQuotation = new Quotation
            {
                RequestRevisionId = taxShipRev.Id,
                SupplierId = supplierId,
                SupplierRef = "Q-REF-TAXSHIP-01",
                Source = "Seed",
                ValidUntil = seedDate.AddDays(30),
                Currency = "VND",
                ShippingFee = 20_000.00m,
                TotalAmount = 420_000.00m,
                CommittedDeliveryDate = seedDate.AddDays(5),
                Status = "Approved"
            };
            db.Quotations.Add(taxShipQuotation);
            await db.SaveChangesAsync(cancellationToken);
        }

        var taxShipQuoteLine = await db.QuotationLines
            .FirstOrDefaultAsync(ql => ql.QuotationId == taxShipQuotation.Id && ql.RequestLineId == taxShipReqLine.Id, cancellationToken);

        if (taxShipQuoteLine is null)
        {
            taxShipQuoteLine = new QuotationLine
            {
                QuotationId = taxShipQuotation.Id,
                RequestLineId = taxShipReqLine.Id,
                UnitPrice = 100_000.00m,
                TaxAmount = 10_000.00m // tổng thuế dòng = 4 * 10,000 = 40,000
            };
            db.QuotationLines.Add(taxShipQuoteLine);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasTaxConfirmation = await db.BudgetConfirmations
            .AnyAsync(bc => bc.BudgetId == budgetId && bc.QuotationId == taxShipQuotation.Id, cancellationToken);

        if (!hasTaxConfirmation)
        {
            db.BudgetConfirmations.Add(new BudgetConfirmation
            {
                BudgetId = budgetId,
                QuotationId = taxShipQuotation.Id,
                ConfirmedBy = confirmedByUserId,
                CheckedAmount = taxShipQuotation.TotalAmount,
                AvailableAmount = 100_000_000.00m,
                Result = "Approved",
                ConfirmedAt = seedTimestamp
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        var taxShipPo = await db.PurchaseOrders
            .FirstOrDefaultAsync(x => x.PoNo == "PO-SEED-TAXSHIP-01" || x.QuotationId == taxShipQuotation.Id, cancellationToken);

        if (taxShipPo is null)
        {
            taxShipPo = new PurchaseOrder
            {
                PoNo = "PO-SEED-TAXSHIP-01",
                RequestId = taxShipReq.Id,
                QuotationId = taxShipQuotation.Id,
                SupplierId = supplierId,
                Currency = "VND",
                Status = "Issued",
                OrderedAt = seedTimestamp
            };
            db.PurchaseOrders.Add(taxShipPo);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasTaxOrderLine = await db.OrderLines
            .AnyAsync(ol => ol.PurchaseOrderId == taxShipPo.Id && ol.QuotationLineId == taxShipQuoteLine.Id, cancellationToken);

        if (!hasTaxOrderLine)
        {
            db.OrderLines.Add(new OrderLine
            {
                PurchaseOrderId = taxShipPo.Id,
                QuotationLineId = taxShipQuoteLine.Id,
                Quantity = 4,
                UnitPrice = 100_000.00m
            });
            await db.SaveChangesAsync(cancellationToken);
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
