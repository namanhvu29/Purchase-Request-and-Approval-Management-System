# Dàn ý Báo cáo Tổng hợp SSI-03 (Dự kiến 20–30 trang)

Bám sát 10 tiêu chí chấm điểm trong `SSI-03_Project_Brief.md`. Hạn nộp phần thô của từng thành viên cho Mạnh: **cuối ngày 18/12/2026**; ghép và rà bản hoàn chỉnh: **19/12/2026**.

---

| Chương | Nội dung chi tiết | Tiêu chí điểm | Phụ trách chính | Số trang dự kiến | Minh chứng / Hình ảnh bắt buộc |
| --- | --- | --- | --- | --- | --- |
| **Trang bìa & Mục lục** | Thông tin đề tài, thành viên, bảng phân công & bảng đóng góp xác nhận | Repo & Tài liệu (0,5đ) | Mạnh | 2 | Bảng đóng góp có xác nhận của 4 thành viên |
| **1. Tổng quan & Yêu cầu** | Bối cảnh SSI-03, phạm vi 1 phòng ban (văn phòng phẩm), 5 vai trò, các quy tắc nghiệp vụ `[Nhóm]` & điểm `[Chưa chốt]` đã xử lý | Yêu cầu & Quy tắc (1,0đ) | Nam Anh + Mạnh | 3–4 | Sơ đồ Use Case 5 vai trò, Bảng ma trận quyền |
| **2. Kiến trúc & Cơ sở dữ liệu** | Kiến trúc 3 tầng (Cloudflare Pages ↔ Railway ASP.NET Core 10 ↔ PostgreSQL), ERD 12 thực thể, migration/seed, cơ chế ngân sách & hạn mức | Kiến trúc & DB (1,0đ) | Kiên | 3–4 | Sơ đồ kiến trúc triển khai, ERD hoàn chỉnh, mô tả khóa chính/ngoại & constraint |
| **3. Thiết kế & Triển khai Backend API** | Cấu trúc project, JWT Bearer & PBKDF2, 5 Role Policies, state machine 11 trạng thái hiện có, xử lý lỗi Problem Details, logic PO & nhận nhiều đợt; bản thảo tại `backend-report-draft.md` | ASP.NET Core API (1,75đ) | Nam Anh | 4–5 | Ảnh Swagger/OpenAPI, sơ đồ chuyển trạng thái, bảng danh sách endpoint |
| **4. Thiết kế & Tích hợp Frontend** | Công nghệ frontend đã chọn, bố cục theo 5 vai trò, luồng màn hình chính, tích hợp JSON contract & xử lý lỗi phía client | Frontend (1,25đ) + Tích hợp (1,0đ) | Trang | 3–4 | Ảnh chụp các màn hình chính (Login, Request, Approval, Quotes, PO/Receipt, Dashboard) |
| **5. Trao đổi dữ liệu XML & XSD** | Cấu trúc XML báo giá, quy tắc XSD 1.0 (7 nhóm trường), chống XXE, validate trước khi ghi DB & giao dịch nguyên vẹn | XML & XSD (0,75đ) | Mạnh | 2–3 | Sơ đồ luồng validate XML, trích đoạn XSD, ảnh kết quả pass (1 XML) & fail chi tiết (2 XML sai) |
| **6. Tổng hợp dữ liệu, Dashboard & Báo cáo** | 6 công thức tính KPI, quy tắc dữ liệu chưa có báo giá, lọc & drill-down, xuất báo cáo, đối chiếu số liệu tính tay | Dashboard & Báo cáo (1,25đ) | Kiên + Trang | 3 | Ảnh Dashboard (KPI, bảng, 2 biểu đồ), bảng đối chiếu tính tay vs API |
| **7. Bảo mật, Kiểm thử & Triển khai** | Kiểm tra dữ liệu server/client, phân quyền & chặn tự duyệt, kịch bản & kết quả kiểm thử API/E2E, triển khai Railway & Cloudflare Pages | Bảo mật & Test (0,75đ) + Deploy (0,75đ) | Mạnh | 3–4 | Bảng tổng hợp kết quả test (`tests/`), ảnh Network tab chứng minh FE gọi API Railway thật |
| **8. Công bố & Kiểm chứng sử dụng AI** | Tóm tắt công cụ, timeline, quy trình kiểm chứng và phân tích chi tiết **≥ 3 trường hợp nhóm sửa/bác bỏ gợi ý của AI** | AI-Usage (1,0đ) | Mạnh (tổng hợp cả nhóm) | 2–3 | Bảng tóm tắt `AI-Usage/`, dẫn chiếu tới log chi tiết trong repo |
| **9. Kết luận & Hạn chế** | Kết quả đạt được, giới hạn phạm vi (1 phòng ban, chưa có thanh toán/tồn kho), hướng phát triển | Tài liệu & Bảo vệ (0,5đ) | Cả nhóm | 1 | — |

---

## Checklist tư liệu từng thành viên cần gửi về trước 18/12
- **Nam Anh:** Sơ đồ Use Case + State Machine + ảnh Swagger + giải thích luồng chặn tự duyệt / PO / nhận nhiều đợt + file `AI-Usage/logs/namanh.md`.
- **Trang:** Ảnh chụp từng màn hình trên Cloudflare Pages + ảnh Network tab gọi Railway API + video quay thao tác ngắn từng luồng + file `AI-Usage/logs/trang.md`.
- **Kiên:** Sơ đồ ERD + bảng công thức báo cáo + bảng đối chiếu tính tay khớp API + thông tin migration/seed + file `AI-Usage/logs/kien.md`.
- **Mạnh:** Bộ XSD/XML + kết quả test tự động + test E2E + tổng hợp `AI-Usage/`, báo cáo, slide, video demo 7–10 phút.
