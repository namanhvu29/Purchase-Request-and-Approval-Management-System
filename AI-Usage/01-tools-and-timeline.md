# Công cụ AI & Dòng thời gian sử dụng

## 1. Danh sách công cụ AI nhóm sử dụng
*(Cập nhật đầy đủ tên công cụ, phiên bản/mô hình và mục đích sử dụng của từng thành viên.)*

| Thành viên | Công cụ AI | Mục đích sử dụng chính | Lưu ý bảo mật |
| --- | --- | --- | --- |
| Nam Anh | ChatGPT / Codex (API workspace; earlier model not independently verifiable) | Analyze, plan, and implement issues #1 and #3; draft API contract and tests | Do not record passwords, tokens, or keys; see `logs/namanh.md` |
| Trang | *(Điền công cụ)* | Hỗ trợ khung giao diện, component, kiểm tra tích hợp API | Không dán token thật |
| Kiên | *(Điền công cụ)* | Tham khảo ERD, migration PostgreSQL, câu lệnh tổng hợp báo cáo | Không dán connection string thật |
| Mạnh | Antigravity (Gemini) | Hỗ trợ phân tích repo, thiết kế khung checklist/XSD 1.0, viết khung xUnit test & rà soát bảo mật | Chỉ dùng dữ liệu mẫu giả lập |

---

## 2. Dòng thời gian tiến độ sử dụng AI (08–20/12/2026)

| Ngày | Giai đoạn | Nội dung có sự hỗ trợ AI | Kiểm chứng của nhóm |
| --- | --- | --- | --- |
| 08/12 | Khởi tạo & `BE-01` | Thiết lập cấu trúc repo, khung auth JWT & draft `api-contract.md` | `dotnet build`, test HTTP 5 vai trò |
| 09/12 | `BE-01` merge & chuẩn bị | Review PR #22, rà soát các điểm chưa chốt | Merge thành công PR #22 |
| 10/12 | `QA-01` | Dựng ma trận checklist, dàn ý báo cáo, khung `AI-Usage`, `quotation.xsd` + 3 XML mẫu + khung xUnit test | Chạy `dotnet test` xác thực XSD & API Auth |
| 11–12/12 | `BE-02` / issue #3 | AI-assisted analysis, plan, request/approval endpoints, tests, and API documentation | Commit `7568f62`; PR #24 merged as `9de3d84`. Separate manual test transcript not retained; see `logs/namanh.md` |
| 13/12 | `QA-03`, `BE-03..04` | Tích hợp nhập/xuất XML báo giá + validate `quotation.xsd` (`QuotationXml.cs`) và integration test round-trip/rollback | Chạy `dotnet test` (7/7 test XML/XSD pass) |
| 16–18/12 | `QA-04`, `DB-04`, `FE-04` | *(Cập nhật theo thực tế)* | |
| 19–20/12 | `QA-05` & Nộp hồ sơ | Tổng hợp báo cáo, `AI-Usage`, slide, video, kiểm tra cuối | Kiểm tra chéo 4 thành viên |
