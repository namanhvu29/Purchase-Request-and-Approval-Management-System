# BE-05 — đối chiếu hợp đồng tích hợp với frontend và database

**Ngày lập:** 13/12/2026. **Trạng thái:** bản đối chiếu từ checkout `feat/issue-6-api-docs` (`9125929`); chờ Trang và Kiên xác nhận. Không coi những mục đề xuất dưới đây là quyết định của họ.

## 1. Màn hình và truy vấn cần Trang xác nhận

Frontend hiện có đăng nhập, điều hướng theo năm vai trò và menu tại `frontend/src/auth/roles.ts`. Các màn hình nghiệp vụ trong `frontend/src/App.tsx` còn dùng `PlaceholderPage`; chưa có lời gọi API của danh sách để xác nhận chính xác bộ lọc giao diện.

| Màn hình trong menu | API hiện có / cách gọi khả thi | Điểm cần xác nhận với Trang |
| --- | --- | --- |
| Requester — My Requests | `GET /api/requests?page=1&pageSize=20&search=...&sortBy=createdAtUtc&sortDirection=desc`; backend tự giới hạn theo người lập | Có cần lọc `status`, tìm theo lý do/tên hàng, những cột sắp xếp nào, và `pageSize` của UI? |
| Approver — Need Approval Queue | `GET /api/requests?status=Submitted&...` | Có cần tìm kiếm/sắp xếp/phân trang; có cần ẩn đề xuất do chính Approver lập khỏi hàng chờ? Backend hiện trả cả đề xuất tự lập trong danh sách nhưng chặn tự duyệt khi thao tác. |
| Approver — Quotation Approval Queue | `GET /api/requests?status=NeedApproved&...`, rồi `GET /api/requests/{id}/quotations/compare` | Có cần tách các đề xuất chưa đủ 2 báo giá/chưa được Finance xác nhận khỏi hàng chờ? API danh sách hiện không có các cờ này. |
| Procurement — Quotations | `GET /api/requests?status=NeedApproved` hoặc `status=QuotationReturned`, rồi xem báo giá theo từng đề xuất | UI có cần một hàng chờ gộp hai trạng thái hay chấp nhận hai lần gọi API? Một đề xuất có tối đa ba báo giá nên API báo giá theo đề xuất chưa phân trang. |
| Procurement — Suppliers | `GET /api/suppliers?search=...` (tìm code/name, trả mảng sắp xếp theo name rồi ID) | Có cần phân trang hoặc lọc khác không? Backend chưa thêm khi chưa có nhu cầu màn hình. |
| Procurement — Purchase Orders | Chỉ có `GET /api/requests/{requestId}/order`; có thể tìm đề xuất `status=Ordered` để mở PO | Có cần API danh sách PO riêng, hay danh sách đề xuất kèm liên kết tới PO là đủ? |
| Finance — Budget Confirmation / Receiving | `GET /api/requests` theo trạng thái rồi gọi `financial-check` hoặc API order theo đề xuất | UI cần những trạng thái nào và có cần hiển thị ngân sách còn lại/hạn mức? Hiện không có API GET ngân sách/hạn mức. |
| Approver/Finance — Dashboard | Chưa có aggregate/report API trong checkout này | Chốt hợp đồng riêng với DB-04 và frontend; không gán cho BE-05 khi chưa có mã. |

**Hợp đồng truy vấn hiện thực:** `GET /api/requests` dùng `page` mặc định 1, `pageSize` mặc định 20 và tối đa 100; `status` không phân biệt hoa thường; `search` tìm trong lý do hoặc tên hàng, tối đa 100 ký tự; `sortBy` là `createdAtUtc`, `updatedAtUtc`, `reason`, `status`; `sortDirection` là `asc`/`desc`. Kết quả `{ items, page, pageSize, totalCount }`; lọc quyền trước khi đếm và tìm kiếm; thứ tự phụ theo ID để phân trang ổn định. `GET /api/suppliers` chỉ nhận `search`, trả mảng để giữ hợp đồng cũ. Trạng thái và tên trường JSON dùng `camelCase` như `docs/api-contract.md`.

## 2. Schema và quy tắc cần Kiên xác nhận

| Chủ đề | Backend hiện thực | Quyết định cần chốt với Kiên |
| --- | --- | --- |
| Migration PostgreSQL | EF Core `InitialRequests`, `SupplierQuotations`, `OrdersAndReceiving` trong `backend/PurchaseRequests.Api/Requests/Migrations/`; không tự migrate khi khởi động ngoài Development | Một `RequestDbContext` hay nhiều context/migration owner? Thứ tự áp dụng migration của BE và DB-02/DB-04; có bảng nào trùng tên hoặc khóa ngoại xung đột? |
| Định danh người dùng | `RequesterId`, `ActorId`, `ApproverId` là username lấy từ JWT; tài khoản cấu hình qua biến môi trường, chưa có bảng `User` | Giữ username làm khóa nghiệp vụ tạm cho demo hay đổi sang `User.Id`? Nếu đổi, cần lộ trình dữ liệu và JWT claim tương ứng. |
| Phòng ban | Backend hiện chưa có bảng/khóa `Department`; phạm vi là một phòng ban | Bảng `Department`, liên kết User/Request và seed nằm ở migration nào? Report theo phòng ban lấy khóa nào? |
| Ngân sách tháng | `monthly_budgets(MonthKey, AvailableAmount)`, khóa `yyyyMM`; Finance kiểm tra tổng giá trị báo giá với `AvailableAmount` của tháng hiện tại | DB-02 có ngân sách theo phòng ban/tháng hoặc các trường tổng, đã dùng, còn lại không? API sẽ đọc giá trị nào? |
| Hạn mức duyệt | `approval_limits(ApproverId, MaximumAmount)` theo username; Admin cấu hình qua `PUT /api/config/approval-limits/{approverId}` | Hạn mức thuộc User, vai trò hay cấp duyệt? Kiên có bảng/cột tương ứng không? |
| Xác nhận tài chính | `quote_financial_checks` lưu quotation, người xác nhận, ngân sách/hạn mức tại thời điểm kiểm tra; thiếu tiền hoặc vượt hạn mức trả về `QuotationReturned` | Khi nào giữ chỗ/trừ ngân sách, xử lý hai yêu cầu đồng thời thế nào, và hoàn ngân sách khi trả/từ chối/nhận thiếu? Trạng thái `QuotationReturned` có được nhóm chấp nhận không? |
| Đơn hàng/nhận hàng | Một PO mỗi đề xuất; receipt nhiều đợt, mỗi dòng tham chiếu PO line; không nhận vượt số lượng PO hoặc số lượng duyệt | DB-02/DB-04 có yêu cầu thêm category/product và các khóa để tổng hợp báo cáo không? Ai tạo seed có thể chạy lặp lại? |

## 3. Điều kiện đánh dấu hợp đồng đã chốt

- Trang xác nhận theo từng màn hình các trường tìm kiếm, bộ lọc, sắp xếp, phân trang, hình dạng response và cách xử lý `401/403/404/409`; ghi nhánh/commit hoặc phản hồi làm bằng chứng.
- Kiên xác nhận ERD/migration đang dùng, khóa User/Department, nguồn số ngân sách/hạn mức và quy tắc giữ chỗ/trừ/hoàn; ghi nhánh/commit hoặc phản hồi làm bằng chứng.
- Nam Anh cập nhật `docs/api-contract.md`, mã và test theo các quyết định đã xác nhận; không tạo API PO/budget/report mới chỉ từ tên menu giữ chỗ.

**Chưa có xác nhận của Trang hoặc Kiên trong checkout này.** Các câu hỏi trên là điểm cần trả lời trước khi coi hợp đồng tích hợp là cuối cùng.
