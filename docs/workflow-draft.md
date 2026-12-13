# Trạng thái và quyền — bản thảo để nhóm rà soát

**Người soạn:** Nam Anh, 08/12/2026; cập nhật 11/12/2026. Các nguyên tắc có nhãn **Đã thống nhất** lấy từ `SSI-03_Project_Brief.md`; tên trạng thái và phân tách các bước dưới đây là **đề xuất kỹ thuật**, chưa phải quyết định cuối của nhóm. Năm trạng thái đầu (`Draft`, `Submitted`, `Returned`, `NeedApproved`, `Rejected`) đã có API trong issue #3 và cần nhóm rà soát trước khi mở rộng sang báo giá.

## Quy tắc đã thống nhất

- Requester sửa/xóa bản nháp; sửa đề xuất bị trả lại rồi gửi lại. Sau khi gửi không tự sửa.
- Approver duyệt hoặc trả lại hoặc từ chối nhu cầu; không tự duyệt đề xuất của mình.
- Procurement Officer nhập 2–3 báo giá, so sánh và lập một PO từ báo giá được duyệt.
- Finance Officer xác nhận ngân sách tháng, duyệt/trả/từ chối báo giá, nhận hàng, đối soát và chuyển chứng từ.
- Administrator quản lý tài khoản/cấu hình, không phê duyệt nghiệp vụ.
- Chỉ nhận đúng mặt hàng, không nhận thừa; nhận thiếu chờ đợt sau. Chỉ đóng khi đủ hàng và ký bàn giao.

## Tên trạng thái đề xuất

| Mã dự kiến | Ý nghĩa | Chuyển tiếp dự kiến |
| --- | --- | --- |
| `Draft` | Nhân viên đang lập | `Submitted` hoặc xóa |
| `Submitted` | Chờ duyệt nhu cầu | `NeedApproved`, `Returned`, `Rejected` |
| `Returned` | Trả nhân viên sửa | `Submitted` |
| `Rejected` | Từ chối cuối, không mở lại | Không có |
| `NeedApproved` | Nhu cầu được duyệt, Procurement chuẩn bị báo giá | `QuotationSubmitted` khi Procurement chủ động gửi 2–3 báo giá hợp lệ |
| `QuotationSubmitted` | Bộ báo giá đã gửi, chờ Finance xem xét | `QuotationReturned`, `Rejected`, hoặc `QuoteApproved` sau xác nhận tài chính |
| `QuotationReturned` | Báo giá được trả về Procurement để sửa/thay | `QuotationSubmitted` sau khi gửi lại 2–3 báo giá hợp lệ |
| `QuoteApproved` | Chọn một báo giá | `Ordered` |
| `Ordered` | Đã tạo một PO | `PartiallyReceived` hoặc `Received` |
| `PartiallyReceived` | Đã nhận đúng hàng nhưng còn thiếu | `Received` qua các đợt giao |
| `Received` | Đã nhận đủ | `Closed` sau ký bàn giao và chuyển chứng từ cho Finance |
| `Closed` | Hoàn thành quy trình | Không có |

Lịch sử chuyển trạng thái cần lưu người thực hiện, thời gian, trạng thái trước/sau, lý do và phiên bản đề xuất. Từ chối/trả lại ở bước báo giá có thể cần trạng thái hoặc đích trả khác; nhóm chưa chốt nên bảng trên chưa dùng để triển khai logic.

## Ma trận quyền bản đầu

| Thao tác | Requester | Approver | Procurement | Finance | Administrator |
| --- | --- | --- | --- | --- | --- |
| Tạo, sửa/xóa nháp của mình | Có | Có nếu là người lập | Có nếu là người lập | Có nếu là người lập | Chưa chốt |
| Gửi/gửi lại đề xuất của mình | Có | Có nếu là người lập | Có nếu là người lập | Có nếu là người lập | Chưa chốt |
| Duyệt/trả lại/từ chối nhu cầu | Không | Có, trừ đề xuất của mình | Không | Không | Không |
| Nhập, so sánh báo giá | Không | Xem | Có | Xem để duyệt | Không |
| Xác nhận ngân sách tháng | Không | Không | Không | Có | Không |
| Duyệt/trả/từ chối báo giá | Không | Không | Không | Có, cần xác nhận ngân sách/hạn mức trước khi duyệt | Không |
| Tạo PO | Không | Không | Có | Không | Không |
| Ghi nhận/đối soát hàng | Chưa chốt | Không | Chưa chốt | Có tham gia | Không |
| Ký bàn giao | Chưa chốt | Không | Chưa chốt | Chưa chốt | Không |
| Quản lý tài khoản/cấu hình | Không | Không | Không | Không | Có |

**Cần nhóm quyết định:** người duyệt thay thế khi Approver tự lập đề xuất; mô hình ngân sách và hạn mức cuối cùng; quyền đọc danh sách/chi tiết cuối cùng. Backend hiện đã có API cho duyệt nhu cầu, báo giá, PO và nhận hàng; frontend nghiệp vụ vẫn là màn hình giữ chỗ.

Một tài khoản hiện mang một vai trò trong token demo. Vì mọi nhân viên có thể lập đề xuất, nhóm cần chốt tài khoản có thể mang nhiều vai trò hay quyền tạo đề xuất được cấp cho các vai trò nhân viên. Không dùng chính sách `RequesterOnly` một cách máy móc để chặn Approver/Procurement/Finance tự lập đề xuất.
