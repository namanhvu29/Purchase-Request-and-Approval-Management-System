# Minh chứng sử dụng AI — Trang (Frontend/Tích hợp)

> Ghi ngay sau mỗi lần dùng AI. Không dán mật khẩu, token, API key, connection string hoặc dữ liệu cá nhân vào prompt hay vào file này.

## 1. Công cụ AI đã dùng

| Công cụ | Model | Mục đích | Thời gian dùng |
| --- | --- | --- | --- |
| Claude Code (ứng dụng desktop) | Claude Opus 5.5 | Tổng hợp nhiệm vụ, lập kế hoạch ghi minh chứng | Từ 10/12/2026 |

## 2. Nhật ký prompt

<!--
Mẫu cho mỗi mục:

### P-XX — <ngày> — <màn hình / issue>
- **Công cụ:**
- **Prompt (nguyên văn):**
  > ...
- **Prompt tiếp theo (nếu có, nguyên văn — các câu nối tiếp ngắn gộp vào đây):**
  > ...
- **Ngữ cảnh đưa cho AI:**
- **Tóm tắt đầu ra:**
- **Đánh giá:** Dùng nguyên / Sửa rồi dùng / Bác bỏ — lý do:
- **Kiểm chứng:**
- **Commit/PR:**
-->

### P-01 — 10/12/2026 — Tổng hợp nhiệm vụ cá nhân
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > tôi là Trang, hãy tổng hợp lại nhiệm vụ của tôi cho tôi
- **Ngữ cảnh đưa cho AI:** AI tự đọc trong repo: `SSI-03_Project_Brief.md`, `docs/implementation-order.md`, `frontend/README.md`, `docs/api-contract.md`.
- **Tóm tắt đầu ra:** Liệt kê vai trò (frontend/tích hợp, deploy Cloudflare Pages), lịch việc 08–20/12, các mốc kiểm soát, danh sách màn hình cần làm. AI cũng chỉ ra: thư mục `frontend/` chưa có mã, framework chưa chốt, việc ngày 08–09/12 đang trễ, hợp đồng API cần Trang rà soát.
- **Đánh giá:** _(điền: Dùng nguyên / Sửa rồi dùng / Bác bỏ — lý do)_
- **Kiểm chứng:** _(điền: ví dụ đã đối chiếu lại bảng lịch mục 8 trong brief)_
- **Commit/PR:** _(không có — chỉ là tra cứu)_

### P-02 — 10/12/2026 — Đề xuất cách ghi minh chứng AI
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Vì tự ghi minh chứng sử dụng AI nên tôi cần bạn đề xuất những phần nào tôi nên ghi vào mục đó?
- **Prompt tiếp theo:**
  > tạo đi
- **Ngữ cảnh đưa cho AI:** `AI-Usage/README.md`, mục 9 của `SSI-03_Project_Brief.md`.
- **Tóm tắt đầu ra:** Đề xuất 7 phần (công cụ, nhật ký prompt, đánh giá đầu ra, kiểm chứng, trường hợp sửa/bác bỏ, dòng thời gian/đóng góp, phản ánh) theo yêu cầu gói `AI-Usage` của đề. Sau prompt tiếp theo, AI tạo file `AI-Usage/trang.md` (file này) theo cấu trúc đó. Theo góp ý của Trang, AI gộp các prompt nối tiếp ngắn vào mục trước thay vì tách riêng.
- **Đánh giá:** _(điền)_
- **Kiểm chứng:** _(điền: ví dụ đã đối chiếu với yêu cầu mục 9 của brief, đã hỏi Mạnh định dạng chung)_
- **Commit/PR:** _(điền)_

## 3. Các trường hợp sửa hoặc bác bỏ gợi ý AI

<!-- Đề yêu cầu báo cáo có ít nhất 3 trường hợp cho cả nhóm. Ghi chi tiết để Mạnh lấy vào báo cáo. -->

| # | Prompt liên quan | AI gợi ý gì | Sai/chưa phù hợp ở đâu | Đã sửa thế nào | Commit |
| --- | --- | --- | --- | --- | --- |
| 1 | | | | | |
| 2 | | | | | |

## 4. Dòng thời gian

| Ngày | Việc đã làm | Phần có AI hỗ trợ (mã prompt) |
| --- | --- | --- |
| 10/12 | Tổng hợp nhiệm vụ, lập khung minh chứng AI | P-01, P-02 |
| 11/12 | | |

## 5. Phần đóng góp: tự làm và AI hỗ trợ

| Hạng mục | Tự làm | AI hỗ trợ | Ghi chú |
| --- | --- | --- | --- |
| Đăng nhập, bố cục, điều hướng | | | |
| Danh sách / form / chi tiết đề xuất | | | |
| Hàng chờ duyệt, lịch sử | | | |
| Nhà cung cấp, báo giá, so sánh | | | |
| PO, nhận hàng, bàn giao | | | |
| Dashboard (KPI, bảng, biểu đồ, lọc) | | | |
| Deploy Cloudflare Pages | | | |

## 6. Phản ánh

<!-- Viết cuối kỳ: AI giúp gì, hay sai ở đâu, lần sau dùng khác đi thế nào. -->
