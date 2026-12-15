# Ma trận Checklist Yêu cầu & Kiểm soát Nộp bài (SSI-03)

Tài liệu đối chiếu toàn bộ yêu cầu **[Đề]** và **[Nhóm]** từ `SSI-03_Project_Brief.md`, gắn với từng Issue và minh chứng cần nộp trước **20/12/2026**.

---

## 1. 5 Điều kiện loại (Bắt buộc 100% — Thiếu 1 mục bị đánh "Chưa hoàn chỉnh")

| # | Điều kiện bắt buộc | Nguồn | Phụ trách | Minh chứng cần có | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| K1 | Frontend & Backend đều triển khai công khai (không demo localhost), FE gọi API thật | `[Đề]` | Trang, Nam Anh, Mạnh | URL Cloudflare Pages + Railway API + video/ảnh Network tab gọi thật | Đã có URL thật & CORS thông (`QA-02` xong; chờ test E2E `QA-04`) |
| K2 | Đủ cả 2 tầng (Frontend + Backend + PostgreSQL) hoạt động thông suốt | `[Đề]` | Cả nhóm | Test E2E tạo dữ liệu từ UI → lưu PostgreSQL → tải lại giữ nguyên | Đã thông API → PostgreSQL (`QA-02` xong; chờ E2E UI `QA-04`) |
| K3 | XML nhập phải kiểm tra bằng XSD **trước khi ghi DB**; tệp sai trả lỗi cụ thể, không lưu dở dang | `[Đề]`/`[Nhóm]` | Mạnh, Nam Anh | `quotation.xsd`, 1 XML hợp lệ, 2 XML sai, API test chứng minh rollback/không ghi | Xong (`QA-01` + `QA-03` đã merge) |
| K4 | Báo cáo tổng hợp có số liệu từ dữ liệu mẫu (không biến giá trị chưa có báo giá thành `0`) | `[Đề]`/`[Nhóm]` | Kiên, Trang | Dashboard >= 3 KPI, 1 bảng, 2 biểu đồ, lọc, drill-down, xuất báo cáo + file đối chiếu tay | Chưa xong |
| K5 | Hồ sơ `AI-Usage` đầy đủ 7 thành phần và ≥ 3 ca nhóm sửa/bác bỏ gợi ý AI | `[Đề]` | Cả nhóm (Mạnh tổng hợp) | Thư mục `AI-Usage/` đủ log 4 thành viên + bảng `03-ai-corrections.md` | Đã đủ ≥ 4 ca (`C1..C4`), còn chờ log của Kiên & phần cuối `FE-04` |

> **Quy tắc bảo vệ (Điểm 0):** Mọi thành viên phải tự giải thích được phần mình làm (truy vết FE → API → DB, giải thích XSD/XML, tính lại số báo cáo, giải thích chỗ đã sửa AI).

---

## 2. Ngưỡng tối thiểu hệ thống (`[Đề]`)

| Thành phần | Ngưỡng tối thiểu | Phạm vi SSI-03 đã chốt (`[Nhóm]`) | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| Thực thể nghiệp vụ | ≥ 6 thực thể liên quan | 12 thực thể (bắt buộc có `Department` dù chỉ 1 phòng ban) | `DB-01` | Chưa xong |
| Màn hình nghiệp vụ | ≥ 5 màn hình | Đề xuất 8 màn hình + Login | `FE-01..04` | Chưa xong |
| REST API | ≥ 12 endpoint có ý nghĩa | Auth + Requests/Lines + Approvals + Suppliers/Quotes + XML + Budget + PO + Receipts | `BE-01..05`, `DB-04` | `BE-01..05` & `QA-03` xong (còn API báo cáo `DB-04`) |
| Vai trò & Demo | Đủ 5 vai trò + tài khoản demo | `Requester`, `Approver`, `ProcurementOfficer`, `FinanceOfficer`, `Administrator` | `BE-01`, `DB-01` | Đã cấu hình & kiểm chứng 5/5 tài khoản trên Railway (`QA-02`) |
| OpenAPI / Swagger | Có tài liệu API tương tác | `/swagger` & `/openapi/v1.json` (có Bearer scheme) | `BE-01`, `BE-05` | Xong (`BE-05`, PR #29 đã merge) |

---

## 3. Checklist Quy tắc Nghiệp vụ & Dữ liệu

| Mã | Yêu cầu nghiệp vụ | Nguồn | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| BR-01 | Đề xuất ban đầu gồm tên hàng, số lượng, lý do; **không có giá dự kiến** | `[Nhóm]` | `BE-02`, `FE-02` | Chưa xong |
| BR-02 | Chỉ sửa/xóa trực tiếp khi ở `Draft`; sau khi `Submitted` không tự sửa (trừ khi `Returned`) | `[Nhóm]` | `BE-02` | Chưa xong |
| BR-03 | Duyệt nhu cầu là quyết định **toàn bộ** (Approve / Return / Reject), 1 cấp duyệt, **cấm tự duyệt** | `[Nhóm]` | `BE-02` | Chưa xong |
| BR-04 | Đề xuất `Rejected` không được mở lại | `[Nhóm]` | `BE-02` | Chưa xong |
| BR-05 | Bắt buộc **2–3 báo giá hợp lệ** (không ngoại lệ 1 báo giá); so sánh gồm tiền hàng + thuế + phí giao + thời gian giao | `[Nhóm]` | `BE-03`, `FE-03` | Chưa xong |
| BR-06 | `FinanceOfficer` xác nhận ngân sách tháng và duyệt báo giá; không dùng hạn mức Approver theo quyết định mới của Nam Anh | `[Nhóm]` + cập nhật 15/12 | `DB-02`, `BE-03` | Đã triển khai trên nhánh `refactor/budget-only-finance-approval` |
| BR-07 | 1 đề xuất → tối đa 1 PO cho 1 nhà cung cấp từ báo giá được duyệt | `[Nhóm]` | `BE-04`, `DB-03` | Chưa xong |
| BR-08 | Nhận hàng nhiều đợt: chỉ nhận đúng mặt hàng, **cấm giao thừa** (vượt PO hoặc lượng duyệt); thiếu thì ghi sai lệch | `[Nhóm]` | `BE-04`, `FE-04` | Chưa xong |
| BR-09 | Chỉ đóng (`Closed`) khi đã nhận đủ hàng, ký bàn giao và chuyển chứng từ cho kế toán | `[Nhóm]` | `BE-04`, `FE-04` | Chưa xong |
| BR-10 | Lưu lịch sử trạng thái và dấu vết kiểm toán (ai, lúc nào, trạng thái trước/sau, lý do, phiên bản) | `[Đề]` | `BE-02..04` | Chưa xong |
| BR-11 | XML báo giá: hỗ trợ cả **nhập và xuất**; XSD kiểm tra 7 nhóm trường (NCC, hiệu lực, tiền tệ, dòng hàng, giá, thuế, giao hàng) | `[Đề]`/`[Nhóm]` | `QA-01`, `QA-03` | Xong (`QuotationXml.cs` + `QuotationXmlApiTests`) |
| BR-12 | Dashboard: ≥ 3 KPI, 1 bảng, 2 biểu đồ, lọc ngày & chiều nghiệp vụ, drill-down, xuất báo cáo; chưa có báo giá không biến thành `0` | `[Đề]`/`[Nhóm]` | `DB-04`, `FE-04` | Chưa xong |

---

## 4. Các mục `[Chưa chốt]` cần khóa sớm (Mục 10 trong Brief)

- [ ] **Framework Frontend** (`Trang` + cả nhóm) — ghi vào `docs/decisions.md`.
- [ ] **ORM / Migration** (`Kiên` + `Nam Anh`) — EF Core + Npgsql hay công cụ khác.
- [ ] **Người duyệt thay thế** khi `Approver` tự lập đề xuất (`Nam Anh` + cả nhóm).
- [ ] **Quyền Finance khi thiếu ngân sách** và quy tắc trả lại vs từ chối ở bước báo giá (`Kiên` + `Nam Anh`).
- [ ] **Thời điểm giữ/trừ/hoàn ngân sách tháng** (`Kiên` + `Nam Anh`).
- [ ] **Quy tắc báo cáo chi tiết**: phân bổ thuế/phí giao theo dòng, mốc ngày lọc tháng, xử lý bản ghi bị trả/từ chối, chậm trễ khi giao thiếu (`Kiên`).
- [ ] **XML chi tiết & trùng lặp**: nhận diện báo giá trùng khi import XML, quy tắc hết hạn báo giá (`Mạnh` + `Nam Anh` + `Kiên`).

---

## 5. Danh mục Hồ sơ Nộp cuối kỳ (19–20/12 — Issue `#21`)

- [ ] URL repository GitHub & lịch sử commit/branch/PR đầy đủ của 4 thành viên.
- [ ] URL Backend (Railway) + Swagger/OpenAPI hoạt động.
- [ ] URL Frontend (Cloudflare Pages) gọi được Backend Railway.
- [ ] Bộ tài khoản demo đủ 5 vai trò.
- [ ] Migration & Seed PostgreSQL chạy lặp lại được.
- [ ] `xml-samples/quotation.xsd`, 1 XML hợp lệ, 2 XML sai.
- [ ] Bộ kiểm thử API (`tests/`) + minh chứng kết quả chạy (`QA-02`, `QA-03`, `QA-04`).
- [ ] Sơ đồ Use Case, Kiến trúc, Database (ERD).
- [ ] Báo cáo tổng hợp (20–30 trang).
- [ ] Thư mục `AI-Usage/` hoàn chỉnh (đủ 7 thành phần + ≥ 3 ca sửa/bác bỏ AI).
- [ ] Bảng đóng góp được cả 4 thành viên xác nhận.
- [ ] Video demo (7–10 phút) + Slide bảo vệ.
