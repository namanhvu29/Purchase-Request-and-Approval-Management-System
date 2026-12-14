# Kịch bản Video Demo & Kiểm thử E2E SSI-03 (Mục tiêu: 8–9 phút)

Tài liệu dùng chung cho kiểm thử đầu cuối **`QA-04` (`#20`)** và quay video nộp **`QA-05` (`#21`, yêu cầu 7–10 phút)**.

---

## Chuẩn bị trước khi quay (Checklist 2 phút)
- Mở sẵn 3 tab: (1) **Frontend Cloudflare Pages URL**, (2) **Swagger UI** (`https://<railway-api>/swagger`), (3) **DevTools → Network tab** (lọc `Fetch/XHR` để chứng minh Frontend gọi trực tiếp Railway API, không chạy `localhost`).
- Chuẩn bị sẵn 3 file XML trong `xml-samples/`: `quotation-valid.xml` (đã cập nhật `requestId` khớp đề xuất demo hoặc dùng file mẫu), `quotation-invalid-missing-fields.xml`, `quotation-invalid-constraints.xml`.
- Đảm bảo PostgreSQL trên Railway đã chạy migration và có đủ dữ liệu mẫu (nhà cung cấp, ngân sách tháng, hạn mức Approver, 5 tài khoản demo).

---

## Lịch phân bổ thời lượng (Tổng ~8 phút 30 giây)

| Phân đoạn | Thời lượng | Nội dung chính | Người trình bày / Vai trò |
| --- | --- | --- | --- |
| **1. Mở đầu & Kiến trúc** | 0:00 – 0:45 (45s) | Giới thiệu đề tài SSI-03, phạm vi 1 phòng ban (văn phòng phẩm), chỉ URL Cloudflare Pages + Railway API + Swagger UI (mở tab Network). | Mạnh |
| **2. Tạo & Trả lại đề xuất** | 0:45 – 2:15 (1p30s) | Đăng nhập `requester` → tạo đề xuất (tên hàng, số lượng, lý do; không có giá dự kiến) → Submit → Đăng nhập `approver` → **Return** kèm lý do. | Requester → Approver |
| **3. Sửa, Gửi lại & Duyệt nhu cầu** | 2:15 – 3:15 (1p) | Đăng nhập `requester` → mở đề xuất `Returned` → sửa số lượng → gửi lại → `approver` bấm **Approve** (nêu rõ quy tắc cấm tự duyệt). | Requester → Approver |
| **4. Báo giá, XML/XSD & Ngân sách** | 3:15 – 5:15 (2p) | Đăng nhập `procurementofficer` → nhập báo giá NCC 1 trên UI → sang Swagger/API thử gửi `quotation-invalid-missing-fields.xml` (bị chặn `400` chi tiết lỗi XSD, DB không đổi) → gửi XML hợp lệ (`201`) → so sánh 2 báo giá (tổng tiền + thời gian giao) → gửi cho Finance → `financeofficer` kiểm tra ngân sách/hạn mức & **Approve** 1 báo giá. | Procurement → Swagger/XML → Finance |
| **5. PO, Nhận thiếu & Đóng luồng** | 5:15 – 7:00 (1p45s) | `procurementofficer` tạo **1 PO** từ báo giá đã duyệt → `financeofficer` ghi nhận hàng **đợt 1 (nhận thiếu)** → trạng thái `PartiallyReceived`, **chưa đóng được** → thử nhập giao thừa/sai mặt hàng bị chặn → ghi nhận **đợt 2 (nhận đủ)** → ký bàn giao, chuyển chứng từ → trạng thái `Closed`. | Procurement → Finance |
| **6. Dashboard, Báo cáo & Kết luận** | 7:00 – 8:30 (1p30s) | Mở **Dashboard** → chỉ ra ≥ 3 KPI, bảng tổng hợp, 2 biểu đồ, lọc theo ngày/nhà cung cấp/trạng thái, drill-down xuống chi tiết, xuất báo cáo → mở lại danh sách chứng minh dữ liệu đã lưu bền vững trong PostgreSQL. | Mạnh / Trang / Kiên |

---

## Các điểm bắt buộc phải xuất hiện rõ trên màn hình
1. Thanh địa chỉ trình duyệt là URL **Cloudflare Pages** (không phải `localhost`), tab **Network** hiển thị request gửi tới domain **Railway**.
2. Thao tác sai quyền/âm tính được thử ít nhất 2 chỗ (ví dụ: không tự duyệt được đề xuất của mình; XML sai bị XSD chặn trả `400` không ghi dở dang; nhận thừa bị từ chối).
3. Sau khi tạo/cập nhật, tải lại trang (`F5`) chứng minh dữ liệu được lưu bền vững trên **PostgreSQL**.
