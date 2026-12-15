# Quyết định của nhóm

Ghi ngày, người thống nhất và lựa chọn cuối cùng. Không viết giả định thành quyết định.

## Đã thống nhất

- 08/12/2026: phạm vi một phòng ban, mua văn phòng phẩm cho công ty nhỏ.
- Backend ASP.NET Core 10 Web API; database PostgreSQL; API + DB trên Railway; frontend web trên Cloudflare Pages.
- Một cấp duyệt nhu cầu bởi Approver; Finance xác nhận ngân sách tháng và duyệt báo giá.
- Bắt buộc 2–3 báo giá; ưu tiên giá; nhận thiếu đúng mặt hàng thì ghi sai lệch, chỉ đóng khi đủ hàng và ký bàn giao.

## Cần chốt trước khi code phần liên quan

- Framework frontend.
- Cách xác thực, ORM/migration và cách cấu hình môi trường.
- Danh sách trạng thái và điều kiện chuyển; quyền chi tiết 5 vai trò.
- Cách tính hạn mức/ngân sách tháng, số liệu mẫu và quy tắc khi vượt hạn mức/thiếu ngân sách.
- Cấu trúc XML báo giá, phiên bản XSD và thông báo lỗi.
- Công thức báo cáo chi tiết: thuế/phí giao, mốc thời gian, bản ghi bị trả lại/từ chối, giao thiếu.

## Bản triển khai đề xuất, chờ nhóm xác nhận

- 08/12/2026, Nam Anh: issue #1 dùng JWT Bearer và cấu hình tài khoản demo qua biến môi trường để có thể thử đăng nhập/phân quyền trước khi Kiên hoàn tất database. Mật khẩu chỉ lưu dưới dạng PBKDF2 hash. Đây là lớp tài khoản tạm cho bản đầu, chưa phải quyết định về nơi lưu người dùng lâu dài hoặc chức năng quản lý tài khoản.
- 11/12/2026, Trang: issue #7 dựng frontend bằng React 19 + TypeScript, Vite và React Router; build ra file tĩnh cho Cloudflare Pages. Phiên đăng nhập lưu trong `sessionStorage`. Chờ nhóm xác nhận framework.
- Tên trạng thái, ma trận quyền và endpoint nghiệp vụ đang ở dạng bản thảo tại `workflow-draft.md` và `api-contract.md`. Trang, Kiên và cả nhóm cần rà soát trước khi coi là hợp đồng chung.
- 11/12/2026, triển khai issue #3 trên nhánh riêng: EF Core với migration PostgreSQL cho `purchase_requests`, `request_lines`, `request_history`; SQLite chỉ dùng ở Development/test. Lưu username từ JWT làm ID người lập/người thao tác, xóa mềm bản nháp, dùng `version` chống ghi đè và lưu snapshot mỗi lần thay đổi. Đây là lựa chọn kỹ thuật tạm; Kiên cần rà soát với ERD/User/migration chung và Trang cần rà soát JSON.
- Với một phòng ban và chưa có danh sách người duyệt được phân công, API #3 hiện cho mọi tài khoản Approver duyệt đề xuất ở `Submitted` nếu không phải đề xuất của chính mình. Cần nhóm xác nhận cách chỉ định quản lý trực tiếp và người duyệt thay thế trước khi coi quy tắc này là cuối cùng.

## Issue #4 decisions (12/12/2026)

- Nam Anh chose to return the quotation stage when configured monthly budget is insufficient or the need Approver's configured monetary limit is exceeded. Issue #5 implements this as `QuotationReturned`, with a reason in history; Procurement can replace quotations before resubmission.
- Quotations are compared by grand total (items + tax + shipping). If grand totals tie, the shorter delivery time is listed first. Finance explicitly selects one quotation.
- This backend stores a temporary monthly available-budget and per-Approver limit configuration to enforce the issue #4 gate. Finance approval now deducts the selected quotation's grand total from the month's available budget in the same transaction as the approval; the earlier note that deduction was undecided is superseded. There is no reservation at financial check and no cancellation/refund endpoint yet. Kiên must reconcile this with the DB-02 budget/limit schema before deployment.
- VND is the current API currency. A rule for other currencies or conversion has not been agreed.

## Issue #5 workflow decision (13/12/2026)

- Quotation return now goes to `QuotationReturned` so Procurement can replace quotations and resubmit them; a returned need still goes to `Returned` for requester revision. Quotation rejection goes to terminal `Rejected`.
- Finance records receipt batches, signs handover, transfers documents in the system, and closes the workflow, as Nam Anh specified. Closing requires full receipt, signed handover, and document transfer.
- A PO is created only from the selected approved quotation; each request can have at most one PO. Order line names, quantities, and prices are stored as a snapshot.

## Điều chỉnh luồng duyệt báo giá (13/12/2026)

- Sau khi Procurement nhập báo giá, Finance kiểm tra ngân sách và duyệt/chọn báo giá thay cho Approver đã duyệt nhu cầu. Finance cũng xử lý trả lại hoặc từ chối báo giá. Approver chỉ duyệt/trả/từ chối nhu cầu. Procurement tạo PO sau khi Finance duyệt báo giá; các bước nhận hàng và đóng đề xuất giữ nguyên.
- Hạn mức hiện vẫn gắn với Approver duyệt nhu cầu trong cấu hình tạm. Cần thống nhất lại ý nghĩa hạn mức này khi tích hợp mô hình ngân sách cuối cùng.

## Gửi báo giá chủ động (13/12/2026)

- Procurement chuẩn bị báo giá ở `NeedApproved` hoặc `QuotationReturned` và chỉ gửi cho Finance khi gọi API `/quotations/submit` với 2–3 báo giá hợp lệ. Trạng thái sau khi gửi là `QuotationSubmitted`; Finance không xem hoặc xử lý bộ báo giá trước bước này. Báo giá đã gửi bị khóa sửa cho đến khi Finance trả lại.
