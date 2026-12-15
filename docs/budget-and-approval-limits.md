# Quyết định nghiệp vụ — Ngân sách tháng & Hạn mức phê duyệt (Issue #13)

## 1. Ngân sách tháng (`Budget`)
* Ngân sách được cấu hình theo từng phòng ban (`DepartmentId`) và từng tháng, chuẩn hóa về ngày mùng 1 của tháng (`YYYY-MM-01`).
* `[Giả định]` Tháng ngân sách áp dụng cho báo giá được xác định theo `RequestRevision.SubmittedAt` (nếu có), mặc định lấy tháng của ngày kiểm tra hiện tại nếu chưa có thời điểm gửi.
* **Khi thiếu ngân sách hoặc ngân sách khả dụng không đủ:**
  * Hệ thống ghi nhận kết quả kiểm tra không đạt (`IsBudgetSufficient = false`), kế toán xác nhận ở trạng thái `Insufficient` (nếu có bản ghi ngân sách), và bước duyệt báo giá bị chặn (trả mã `422 Unprocessable Entity` kèm lý do cụ thể).

## 2. Xác nhận ngân sách của Kế toán (`BudgetConfirmation`)
* Báo giá cần có bản ghi xác nhận ngân sách gần nhất hợp lệ (`Sufficient` / `CONFIRMED` / `Approved`) từ vai trò tài chính/kế toán (`FINANCE` / `FinanceOfficer`).
* Nếu `Quotation.TotalAmount` thay đổi sau lần xác nhận ngân sách gần nhất (`CheckedAmount != Quotation.TotalAmount`), bản xác nhận cũ không còn hợp lệ và bắt buộc kế toán xác nhận lại.

## 3. Hạn mức phê duyệt (`ApprovalLimit`)
* Hạn mức cấu hình theo vai trò (`RoleId` / `Role.Code`), mức tối đa (`MaxAmount`), loại tiền (`Currency`) và khoảng thời gian hiệu lực (`EffectiveFrom` đến `EffectiveTo`, hoặc không giới hạn ngày kết thúc nếu `EffectiveTo == null`).
* Không cho phép tạo/cập nhật hai cấu hình hạn mức chồng lấn khoảng ngày hiệu lực trên cùng một vai trò.
* Khi giá trị báo giá vượt `MaxAmount` của vai trò duyệt hoặc không tìm thấy hạn mức hiệu lực tại ngày duyệt, hành động duyệt báo giá bị chặn.

## 4. Thời điểm giữ chỗ / trừ ngân sách (`[Giả định]`)
* `[Giả định]` Hiện tại hệ thống đối chiếu ngân sách khả dụng bằng cách lấy `Budget.Amount` trừ đi tổng `Quotation.TotalAmount` của các báo giá đã duyệt (`Approved`) trong cùng phòng ban và tháng (loại trừ chính báo giá đang kiểm tra).
* `[Giả định]` Cơ chế giữ chỗ/trừ ngân sách ở thời điểm xác nhận ngân sách hay khi tạo đơn mua hàng (`PurchaseOrder`) hoặc khi duyệt yêu cầu (`RequestRevision`) cần được nhóm chốt thống nhất trong các issue/PR tiếp theo.
