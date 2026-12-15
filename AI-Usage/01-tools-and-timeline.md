# Công cụ AI & Dòng thời gian sử dụng

## 1. Danh sách công cụ AI nhóm sử dụng
*(Cập nhật đầy đủ tên công cụ, phiên bản/mô hình và mục đích sử dụng của từng thành viên.)*

| Thành viên | Công cụ AI | Mục đích sử dụng chính | Lưu ý bảo mật |
| --- | --- | --- | --- |
| Nam Anh | ChatGPT / Codex (API workspace; earlier model not independently verifiable) | Analyze, plan, and implement issues #1 and #3; draft API contract and tests | Do not record passwords, tokens, or keys; see `logs/namanh.md` |
| Trang | Claude Code (Claude Opus 5.5), Codex (model chưa ghi nhận) | Claude dựng frontend React + TypeScript, chỉnh giao diện và nối API (`FE-01..04`, Admin). Codex rà mã, chạy build/test và hỗ trợ kiểm tra bản deploy. Xem [nhật ký của Trang](trang.md). | Không ghi mật khẩu, token hoặc thông tin cấu hình bí mật. |
| Kiên | *(Điền công cụ)* | Tham khảo ERD, migration PostgreSQL, câu lệnh tổng hợp báo cáo | Không dán connection string thật |
| Mạnh | Antigravity (Gemini) | Hỗ trợ phân tích repo, thiết kế checklist/XSD 1.0, tích hợp XML/XSD API, viết xUnit test, kịch bản video & nháp báo cáo | Chỉ dùng dữ liệu mẫu giả lập |

---

## 2. Dòng thời gian tiến độ sử dụng AI (08–20/12/2026)

| Ngày | Giai đoạn | Nội dung có sự hỗ trợ AI | Kiểm chứng của nhóm |
| --- | --- | --- | --- |
| 08/12 | Khởi tạo & `BE-01` | Thiết lập cấu trúc repo, khung auth JWT & draft `api-contract.md` | `dotnet build`, test HTTP 5 vai trò |
| 09/12 | `BE-01` merge & chuẩn bị | Review PR #22, rà soát các điểm chưa chốt | Merge thành công PR #22 |
| 10/12 | `QA-01` | Dựng ma trận checklist, dàn ý báo cáo, khung `AI-Usage`, `quotation.xsd` + 3 XML mẫu + khung xUnit test | Chạy `dotnet test` xác thực XSD & API Auth |
| 11–12/12 | `BE-02` / issue #3 | AI-assisted analysis, plan, request/approval endpoints, tests, and API documentation | Commit `7568f62`; PR #24 merged as `9de3d84`. Separate manual test transcript not retained; see `logs/namanh.md` |
| 13/12 | `QA-03`, `BE-03..04` | Tích hợp nhập/xuất XML báo giá + validate `quotation.xsd` (`QuotationXml.cs`) và integration test round-trip/rollback | Chạy `dotnet test` (7/7 test XML/XSD pass); PR #30 merged (`0516b90`) |
| 14/12 | `BE-05`, `FE-02..03`, chuẩn bị `QA-04/05` | Nam Anh xong Swagger/query (`BE-05`); Trang xong UI đề xuất/báo giá/PO (`FE-02..03`); Mạnh soạn bản nháp báo cáo, kịch bản video 7–10p và tổng hợp `AI-Usage` | `dotnet test` trên `main` (`21 pass`, 5 fail do `BUG-001` chờ merge PR `QA-02`); `npm run build` |
| 15/12 | Trang · `FE-04` và Admin | Hoàn thiện nhận hàng nhiều đợt, bàn giao, Dashboard Finance, cấu hình Cloudflare Pages, quản lý tài khoản và ngân sách. | Trang tự kiểm tra lịch sử giao, tải lại sau bàn giao và đổi khoảng ngày trên Dashboard. Ảnh Network ghi API Railway trả `200 OK` từ bản Pages. PR #39 và #44. |
| 15–18/12 | `QA-02`, `QA-04`, `DB-01..05` | *(Bổ sung tiến độ DB và QA của các thành viên phụ trách.)* | |
| 19–20/12 | `QA-05` & Nộp hồ sơ | Tổng hợp báo cáo, `AI-Usage`, slide, video, kiểm tra cuối | Kiểm tra chéo 4 thành viên |
