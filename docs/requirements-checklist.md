# Ma trận Checklist Yêu cầu & Kiểm soát Nộp bài (SSI-03)

Tài liệu đối chiếu toàn bộ yêu cầu **[Đề]** và **[Nhóm]** từ `SSI-03_Project_Brief.md`, gắn với từng Issue và minh chứng cần nộp trước **20/12/2026**.  
*(Cập nhật lần cuối: 17/12/2026 theo nhánh `main` `97d2703`.)*

---

## 1. 5 Điều kiện loại (Bắt buộc 100% — Thiếu 1 mục bị đánh "Chưa hoàn chỉnh")

| # | Điều kiện bắt buộc | Nguồn | Phụ trách | Minh chứng cần có | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| K1 | Frontend & Backend đều triển khai công khai (không demo localhost), FE gọi API thật | `[Đề]` | Trang, Nam Anh, Mạnh | URL Cloudflare Pages + Railway API + ảnh Network tab `200 OK` (Figure 17) + video demo | **Xong hạ tầng & ảnh Network tab** (`QA-02`, `QA-04`); chờ quay video demo (`QA-05`) |
| K2 | Đủ cả 2 tầng (Frontend + Backend + PostgreSQL) hoạt động thông suốt | `[Đề]` | Cả nhóm | Test E2E (`e2e-verify-deployed.ps1` 17/17 Passed, Request `887d899d` -> `Closed`) + 12 ảnh UI live | **Xong** (`QA-02`, `QA-04`, PR #46, #47) |
| K3 | XML nhập phải kiểm tra bằng XSD **trước khi ghi DB**; tệp sai trả lỗi cụ thể, không lưu dở dang | `[Đề]`/`[Nhóm]` | Mạnh, Nam Anh | `quotation.xsd`, 1 XML hợp lệ, 2 XML sai, 7 xUnit test + UI Import/Export XML & lỗi thân thiện (PR #54, #55) | **Xong** (`QA-01`, `QA-03`, PR #30, #54, #55) |
| K4 | Báo cáo tổng hợp có số liệu từ dữ liệu mẫu (không biến giá trị chưa có báo giá thành `0`) | `[Đề]`/`[Nhóm]` | Kiên, Trang | FO Dashboard 4 KPI, 1 bảng 7 danh mục, 2 biểu đồ, bộ lọc, nút tải CSV + đối chiếu tay 3 PO (`1,281,181.60` VND) trong `docs/DB-05/DB-05-Done.md` | **Xong** (`DB-04`, `DB-05`, `FE-04`, PR #53, #54) |
| K5 | Hồ sơ `AI-Usage` đầy đủ 7 thành phần và ≥ 3 ca nhóm sửa/bác bỏ gợi ý AI | `[Đề]` | Cả nhóm (Mạnh tổng hợp) | Thư mục `AI-Usage/` đủ 4 thành viên, bảng đóng góp `[x]`, **8 ca `C1..C8`** trong `03-ai-corrections.md` | **Gần xong** (còn merge PR #50 của Trang & điền tên tool AI của Kiên ở `01-tools-and-timeline.md`) |

> **Quy tắc bảo vệ (Điểm 0):** Mọi thành viên phải tự giải thích được phần mình làm (truy vết FE → API → DB, giải thích XSD/XML, tính lại số báo cáo, giải thích chỗ đã sửa AI).

---

## 2. Ngưỡng tối thiểu hệ thống (`[Đề]`)

| Thành phần | Ngưỡng tối thiểu | Thực tế đã triển khai trên `main` | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| Thực thể nghiệp vụ | ≥ 6 thực thể liên quan | **17 bảng PostgreSQL** (8 migrations, ERD `docs/DB-05/ERD_Final.pdf`; phạm vi 1 phòng ban theo thống nhất nhóm) | `DB-01..05` | **Xong** |
| Màn hình nghiệp vụ | ≥ 5 màn hình | **21 routes / 5 workspace** theo 5 vai trò trên React 19 + TypeScript (Cloudflare Pages) | `FE-01..04` | **Xong** |
| REST API | ≥ 12 endpoint có ý nghĩa | **50 active endpoints** (8 nhóm: Auth, Admin Users, Catalog, Requests, Suppliers/Budgets, Quotations/XML, Orders/Receipts, FO Dashboard) | `BE-01..05`, `QA-03`, `DB-04` | **Xong** |
| Vai trò & Demo | Đủ 5 vai trò + tài khoản demo | `Requester`, `Approver`, `ProcurementOfficer`, `FinanceOfficer`, `Administrator` (seed PBKDF2 trên Railway, kiểm chứng 5/5 ở `QA-02`, công bố ở `README.md`) | `BE-01`, `QA-02` | **Xong** |
| OpenAPI / Swagger | Có tài liệu API tương tác | `/swagger` & `/openapi/v1.json` trên Railway (`ApiDocs__Enabled=true`, có JWT Bearer scheme) | `BE-05`, `QA-02` | **Xong** |

---

## 3. Checklist Quy tắc Nghiệp vụ & Dữ liệu

| Mã | Yêu cầu nghiệp vụ | Nguồn | Issue | Trạng thái |
| --- | --- | --- | --- | --- |
| BR-01 | Đề xuất ban đầu gồm danh mục, tên hàng, số lượng, lý do; **không có giá dự kiến**; tự gộp dòng hàng trùng | `[Nhóm]` | `BE-02`, `FE-02` | **Xong** (`RequestEndpoints.cs`, `DuplicateLineMergeTests`) |
| BR-02 | Chỉ sửa/xóa trực tiếp khi ở `Draft`; sau khi `Submitted` không tự sửa (trừ khi `Returned`) | `[Nhóm]` | `BE-02` | **Xong** (`RequestApiTests`, `e2e-verify-deployed.ps1`) |
| BR-03 | Duyệt nhu cầu là quyết định **toàn bộ** (Approve / Return / Reject), 1 cấp duyệt, **cấm tự duyệt** (`403`) | `[Nhóm]` | `BE-02` | **Xong** (`RequestEndpoints.cs`, `RequestApiTests`) |
| BR-04 | Đề xuất `Rejected` là trạng thái cuối, không được mở lại | `[Nhóm]` | `BE-02`, `BE-03` | **Xong** (`RequestApiTests`, `QuotationApiTests`) |
| BR-05 | Bắt buộc **2–3 báo giá hợp lệ** từ NCC khác nhau cùng danh mục; so sánh gồm tiền hàng + thuế + phí giao + thời gian giao | `[Nhóm]` | `BE-03`, `FE-03` | **Xong** (`Quotations.cs`, `QuotationApiTests`) |
| BR-06 | `FinanceOfficer` xác nhận ngân sách tháng và duyệt báo giá (trừ ngân sách nguyên tử `AvailableAmount >= amount`); không dùng hạn mức Approver theo quyết định nhóm | `[Nhóm]` + cập nhật 15/12 | `DB-02`, `BE-03` | **Xong** (`Quotations.cs`, PR #41, #42, `BudgetOnlyApproval`) |
| BR-07 | 1 đề xuất → tối đa **1 PO** cho 1 nhà cung cấp (Unique index `RequestId`, snapshot giá bất biến) | `[Nhóm]` | `BE-04`, `DB-03` | **Xong** (`Orders.cs`, `OrderFlowTests`, E2E `409` chặn PO thứ 2) |
| BR-08 | Nhận hàng nhiều đợt: chỉ nhận đúng mặt hàng, **cấm giao thừa** (vượt PO hoặc lượng duyệt); thiếu thì ghi `PartiallyReceived` | `[Nhóm]` | `BE-04`, `FE-04` | **Xong** (`Orders.cs`, `OrderFlowTests`, E2E nhận 2 đợt) |
| BR-09 | Chỉ đóng (`Closed`) khi đã nhận đủ hàng (`Received`), ký bàn giao và chuyển chứng từ cho kế toán | `[Nhóm]` | `BE-04`, `FE-04` | **Xong** (`Orders.cs`, `OrderFlowTests`, E2E chặn đóng sớm `409`) |
| BR-10 | Lưu lịch sử trạng thái và dấu vết kiểm toán bất biến (ai, lúc nào, trạng thái trước/sau, lý do, phiên bản) | `[Đề]` | `BE-02..04` | **Xong** (`request_history`, 19 events trên Request E2E) |
| BR-11 | XML báo giá: hỗ trợ cả **nhập và xuất** (API + UI); XSD 1.0 kiểm tra 7 nhóm trường + chống XXE trước khi chạm DB | `[Đề]`/`[Nhóm]` | `QA-01`, `QA-03`, PR #54–#55 | **Xong** (`QuotationXml.cs`, `QuotationEntryPage.tsx`, 7 xUnit tests) |
| BR-12 | Dashboard: 4 KPI, 1 bảng 7 danh mục, 2 biểu đồ, lọc ngày/chiều nghiệp vụ, API drill-down, xuất CSV; chưa có báo giá trả `null` (không biến thành `0`) | `[Đề]`/`[Nhóm]` | `DB-04`, `DB-05`, `FE-04`, PR #54 | **Xong** (`FoDashboardEndpoints.cs`, `DashboardPage.tsx`, `DB-05-Done.md`) |

---

## 4. Các mục `[Chưa chốt]` đã khóa quyết định (Mục 10 trong Brief)

- [x] **Framework Frontend** (`Trang` + cả nhóm): React 19 + TypeScript + Vite 8 + React Router 7.
- [x] **ORM / Migration** (`Kiên` + `Nam Anh`): EF Core 10 + Npgsql (PostgreSQL Railway) / SQLite (Dev & CI), 8 Code-First migrations.
- [x] **Tách quyền duyệt nhu cầu & duyệt báo giá** (`Nam Anh` + cả nhóm): Approver duyệt nhu cầu (cấm tự duyệt `403`); FinanceOfficer kiểm tra ngân sách và duyệt/trả/từ chối báo giá (ca C7).
- [x] **Quyền Finance khi thiếu ngân sách**: Thiếu ngân sách tháng tự động trả lại `QuotationReturned` kèm lý do; không cho duyệt (`409`).
- [x] **Thời điểm trừ ngân sách tháng**: Trừ nguyên tử (`WHERE AvailableAmount >= amount`) ngay khi Finance duyệt báo giá (`QuoteApproved`, PR #41, ca C6).
- [x] **Quy tắc báo cáo chi tiết** (`Kiên`): Phân bổ thuế & phí giao theo tỷ trọng `lineSubtotal / poSubtotal`, lọc khoảng nửa mở `[FromUtc, ToExclusiveUtc)`, giữ `null` cho đề xuất chưa có báo giá (`docs/DB-05/DB-05-Done.md`).
- [x] **XML chi tiết & trùng lặp** (`Mạnh`): XSD 1.0 + chống XXE + 1 MB limit + kiểm tra số học C#; chặn NCC trùng (`409`), hết hạn `validUntil` (`400`), lệch danh mục/dòng hàng (`400`).

---

## 5. Danh mục Hồ sơ Nộp cuối kỳ (Issue `#21` — `QA-05`)

- [x] URL repository GitHub & lịch sử commit/branch/PR đầy đủ của 4 thành viên.
- [x] URL Backend (Railway) + Swagger/OpenAPI hoạt động (`/swagger`, `/openapi/v1.json`, `/health`).
- [x] URL Frontend (Cloudflare Pages) gọi được Backend Railway (có ảnh DevTools Network Tab `200 OK`).
- [x] Bộ tài khoản demo đủ 5 vai trò (`README.md` & Phụ lục B báo cáo).
- [x] Migration (8 migrations) & Seed PostgreSQL (7 danh mục, 35 NCC) chạy lặp lại được.
- [x] `xml-samples/quotation.xsd`, 1 XML hợp lệ, 2 XML sai.
- [x] Bộ kiểm thử API (`tests/`: 48 xUnit tests + `smoke-test-api.ps1` 11/11 + `e2e-verify-deployed.ps1` 17/17) & minh chứng (`deployment-verification.md`).
- [x] Sơ đồ Use Case (4 sơ đồ), Kiến trúc 3 tầng, State Machine 12 trạng thái, Deployment & Database (`docs/DB-05/ERD_Final.pdf`).
- [x] Báo cáo tổng hợp 30 trang chuẩn HaUI (`docs/SSI-03 Final Report.docx` — đã điền trang bìa, đồng bộ `C1..C8` & UI XML/CSV mới).
- [x] Bảng đóng góp 25% × 4 được cả 4 thành viên xác nhận (`AI-Usage/02-contribution-map.md`).
- [ ] Thư mục `AI-Usage/` chốt 100%: chờ merge **PR #50** của Trang (`codex/trang-ai-usage`) và điền tên công cụ AI của **Kiên** ở `AI-Usage/01-tools-and-timeline.md`.
- [ ] Video demo (7–10 phút) quay trực tiếp trên URL Cloudflare Pages + Railway *(đã có kịch bản `docs/demo-video-script.md`; slide bảo vệ không yêu cầu theo xác nhận nhóm)*.
