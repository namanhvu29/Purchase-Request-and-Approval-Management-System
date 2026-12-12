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
- **Đánh giá:** Bản tổng hợp giúp tôi nắm được các đầu việc frontend và tích hợp API thuộc phần mình phụ trách.
- **Kiểm chứng:** Tôi đã đối chiếu các đầu việc frontend trong bản tổng hợp với tài liệu dự án.
- **Commit/PR:** Không có (chỉ tra cứu).

### P-02 — 10/12/2026 — Đề xuất cách ghi minh chứng AI
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Vì tự ghi minh chứng sử dụng AI nên tôi cần bạn đề xuất những phần nào tôi nên ghi vào mục đó?
- **Prompt tiếp theo:**
  > tạo đi
- **Ngữ cảnh đưa cho AI:** `AI-Usage/README.md`, mục 9 của `SSI-03_Project_Brief.md`.
- **Tóm tắt đầu ra:** Đề xuất 7 phần (công cụ, nhật ký prompt, đánh giá đầu ra, kiểm chứng, trường hợp sửa/bác bỏ, dòng thời gian/đóng góp, phản ánh) theo yêu cầu gói `AI-Usage` của đề. Sau prompt tiếp theo, AI tạo file `AI-Usage/trang.md` (file này) theo cấu trúc đó. Theo góp ý của Trang, AI gộp các prompt nối tiếp ngắn vào mục trước thay vì tách riêng.
- **Đánh giá:** Khung nhật ký dễ dùng. Tôi đề nghị gộp các prompt nối tiếp ngắn vào cùng một mục để dễ theo dõi mạch trao đổi.
- **Kiểm chứng:** Tôi đã mở file nhật ký, xác nhận Claude gộp các prompt ngắn theo yêu cầu và đối chiếu các mục trong khung với yêu cầu nộp bài.
- **Commit/PR:** `d643abb` (thêm khung nhật ký và minh chứng ban đầu của Trang).

### P-03 — 11/12/2026 — Tóm tắt project
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > đọc README và các file md rồi tóm tắt project cho t
- **Ngữ cảnh đưa cho AI:** AI tự đọc toàn bộ file `.md` trong repo (README, brief, `docs/`, README các thư mục).
- **Tóm tắt đầu ra:** Tóm tắt công nghệ, 5 vai trò, luồng trạng thái đề xuất, yêu cầu XML/XSD và dashboard, phân công, hiện trạng code (backend mới có đăng nhập JWT; frontend chưa có mã) và các điểm chưa chốt.
- **Đánh giá:** Bản tóm tắt giúp tôi nắm được luồng mua sắm, năm vai trò và hiện trạng frontend lúc đó.
- **Kiểm chứng:** Tôi đã xem lại issue #7 để đối chiếu các đầu việc frontend thuộc phạm vi FE-01.
- **Commit/PR:** Không có (chỉ tra cứu).

### P-04 — 11/12/2026 — Issue #7: dựng frontend, đăng nhập, điều hướng theo vai trò
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Dựng khung frontend chạy được trên máy cho t
- **Ngữ cảnh đưa cho AI:** Ảnh chụp issue #7 [FE-01] và hợp đồng API đăng nhập. Claude tự đọc mã backend. Trang chọn React + Vite + TypeScript cho bản triển khai ban đầu. Claude thử cài .NET 10 qua Homebrew, sau đó dùng script của Microsoft để cài SDK và chạy backend có sẵn. Framework đang chờ nhóm xác nhận.
- **Tóm tắt đầu ra:** Tạo `frontend/` (React 19, TypeScript, Vite, React Router): trang đăng nhập gọi `POST /api/auth/login`, lưu phiên trong `sessionStorage` và kiểm tra lại bằng `GET /api/auth/me`; mỗi vai trò có khu vực riêng (`/requester`, `/approver`, `/procurement`, `/finance`, `/admin`) với menu và màn hình giữ chỗ; vào khu vực vai trò khác bị chuyển tới trang 403; Vite proxy `/api` sang `localhost:5080`. Cập nhật `frontend/README.md`, `docs/decisions.md`, `README.md`.
- **Đánh giá:** Claude làm luôn phần đăng nhập khi tôi mới yêu cầu dựng khung frontend. Sau khi tự thử, tôi giữ phần đăng nhập và điều hướng vì cả năm vai trò đều vào đúng khu vực. Tôi yêu cầu chỉnh giao diện ở P-05.
- **Kiểm chứng:** Tôi tự mở frontend trên trình duyệt và đăng nhập lần lượt bằng 5 tài khoản demo. Cả 5 tài khoản đều vào đúng khu vực và thấy menu tương ứng với vai trò. Khi nhập sai mật khẩu, trang đăng nhập hiện thông báo lỗi. Khi dùng tài khoản Approver mở `/requester`, giao diện hiện trang `403`. Tải lại trang vẫn giữ phiên đăng nhập. Sau khi đăng xuất, mở lại trang yêu cầu đăng nhập đưa tôi về màn hình đăng nhập.
- **Commit/PR:** `be9c361` trên nhánh `feat/issue-7-frontend-login`, PR #25 (gộp chung với phần chỉnh giao diện P-05).

### P-05 — 11/12/2026 — Issue #7: chỉnh giao diện (tiếng Anh, icon menu, màu nền)
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Đổi hết ngôn ngữ trên giao diện về tiếng anh vì project đang làm là của học phần bằng SSI bằng tiếng anh. Phần Tiêu đề bỏ SSI-03, chỉ ghi tên đề tài, Bỏ chữ Demo ở phần tên vai trò đi
- **Prompt tiếp theo:**
  > Giao diện hơi đơn giản. Tên vai trò như Approver nên để in đậm. Phần menu nên để thêm icon cho người dùng dễ sử dụng, thao tác

  > phần menu nên để nền màu khác đi 1 tí

  > Cả tiêu đề ở trên cũng nên cùng màu với menu, nhưng màu menu bạn vừa chỉnh chưa đẹp lăm. Hơi tối so với chữ
- **Ngữ cảnh đưa cho AI:** Ảnh chụp thanh trên của giao diện (tiêu đề "SSI-03 · Mua sắm văn phòng phẩm", tên "Demo Approver") và ảnh chụp khu vực Approver (thanh trên và menu bên trái).
- **Tóm tắt đầu ra:**
  - Đổi mọi chữ trên giao diện sang tiếng Anh (đăng nhập, menu 5 vai trò, trang 403/404, thông báo lỗi). Tiêu đề thành "Purchase Request and Approval Management System". Với tài khoản demo, thanh trên chỉ hiện tên vai trò (bỏ "Demo"); tài khoản thật sẽ hiện họ tên kèm tên vai trò. Vì backend trả thông báo lỗi tiếng Việt, frontend tự chọn thông báo tiếng Anh theo mã HTTP. AI cũng sửa lỗi bố cục màn hẹp (menu bị kéo cao) phát hiện khi kiểm tra.
  - Thêm thư viện icon `lucide-react`; mỗi mục menu của 5 vai trò có icon riêng, có nhãn "MENU", mục đang chọn tô màu cả icon. Thanh trên có logo, biểu tượng người dùng, tên vai trò in đậm, nút "Sign out" có icon. Nới rộng menu lên 280px để tên mục không xuống dòng; trên màn hẹp ẩn biểu tượng người dùng và thu nhỏ tiêu đề.
  - Menu đổi sang nền xanh xám nhạt, vùng nội dung đổi sang nền trắng để hai vùng tách rõ. Trang nhận xét màu đó hơi tối so với chữ; AI đổi sang tông nhạt hơn và cho thanh tiêu đề dùng cùng màu với menu.
- **Đánh giá:** Tôi giữ các thay đổi vì giao diện sau khi chỉnh đã đúng ý tôi.
- **Kiểm chứng:** Tôi mở lại trang đăng nhập và khu vực Approver, thấy nội dung hiển thị bằng tiếng Anh, các biểu tượng trên menu rõ ràng và thanh tiêu đề có cùng màu nền với menu.
- **Commit/PR:** `be9c361` trên nhánh `feat/issue-7-frontend-login`, PR #25 (gộp chung với khung frontend P-04).

### P-06 — 12/12/2026 — Issue #8: trang danh sách đề xuất của Requester
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Giờ làm FE-02 nhé. Trước mắt bạn làm giúp t trang danh sách đề xuất cho Requester, giữ giao diện tiếng Anh như FE-01.
- **Prompt tiếp theo:**
  > Vai trò requester chỉ gửi được đề xuất cho approver về tiêu chí cần thiết thôi. Còn PO mới là người gửi đề xuất về phần giá cho approver. Nên phần Status chỉ cần những trạng thái là Draft, Submitted, Returned-Need Change, aprroved thôi

  > đúng rồi, vẫn có phần rejected
- **Ngữ cảnh đưa cho AI:** Ảnh chụp issue #8 [FE-02]; repo có `docs/api-contract.md` và API đề xuất của Nam Anh (`GET /api/requests`).
- **Tóm tắt đầu ra:** Trang "My Requests" tại `/requester/requests`: bảng lý do, trạng thái (nhãn màu), ngày tạo, ngày cập nhật; lọc theo trạng thái; phân trang 20 dòng; nút "New Request" và "Refresh"; thông báo khi đang tải, lỗi (có nút thử lại) và khi chưa có đề xuất. Bộ lọc và số trang lưu trên URL. AI tạo dữ liệu mẫu qua API, kiểm tra trên trình duyệt và sửa lỗi bảng làm tràn ngang ở cửa sổ hẹp. Sau góp ý của Trang, bộ lọc của Requester chỉ còn Draft, Submitted, Returned – Need change, Approved, Rejected (trạng thái `NeedApproved` hiển thị là "Approved").
- **Đánh giá:** Trang My Requests đã có các thông tin cần xem như lý do, trạng thái và ngày cập nhật. Tôi yêu cầu chỉnh bộ lọc để chỉ giữ năm trạng thái liên quan đến bước duyệt nhu cầu của Requester.
- **Kiểm chứng:** Tôi tự đăng nhập bằng tài khoản Requester, mở trang My Requests và lần lượt chọn cả 5 trạng thái trong bộ lọc để xem danh sách hiển thị ra sao với từng trạng thái.
- **Commit/PR:** `08679b2` trên nhánh `feat/issue-8-request-ui` (chưa mở PR).

## 3. Các trường hợp sửa hoặc bác bỏ gợi ý AI

<!-- Đề yêu cầu báo cáo có ít nhất 3 trường hợp cho cả nhóm. Ghi chi tiết để Mạnh lấy vào báo cáo. -->

| # | Prompt liên quan | AI gợi ý gì | Sai/chưa phù hợp ở đâu | Đã sửa thế nào | Commit |
| --- | --- | --- | --- | --- | --- |
| 1 | P-04, P-05 | Giao diện khung ban đầu (P-04): chữ tiếng Việt, tiêu đề "SSI-03 · Mua sắm văn phòng phẩm", tên tài khoản "Demo Approver", menu chỉ có chữ, tên vai trò không nổi bật. Khi chỉnh (P-05), AI đổi nền menu sang màu xanh xám `#e9eef7` | Học phần dùng tiếng Anh; tiêu đề nên là tên đề tài; chữ "Demo" thừa; giao diện quá đơn giản, menu khó nhận biết; màu menu AI chọn hơi tối so với chữ và thanh tiêu đề không cùng màu với menu | Yêu cầu AI: đổi toàn bộ giao diện sang tiếng Anh, tiêu đề thành "Purchase Request and Approval Management System", bỏ chữ "Demo", in đậm tên vai trò, thêm icon cho menu; làm nhạt màu menu sang `#f4f7fc` và cho thanh tiêu đề cùng màu; kiểm tra lại trên trình duyệt | `be9c361` |
| 2 | P-06 | Bộ lọc trạng thái trang danh sách của Requester liệt kê mọi trạng thái backend có, gồm cả trạng thái bước báo giá ("Quotation approved") | Requester chỉ gửi đề xuất về nhu cầu cho Approver; phần giá do Procurement Officer gửi, nên trạng thái báo giá không thuộc màn hình của Requester | Yêu cầu AI chỉ giữ các trạng thái của bước duyệt nhu cầu: Draft, Submitted, Returned – Need change, Approved, Rejected; kiểm tra lại bộ lọc trên trình duyệt | `08679b2` |

## 4. Dòng thời gian

| Ngày | Việc đã làm | Phần có AI hỗ trợ (mã prompt) |
| --- | --- | --- |
| 10/12 | Tổng hợp nhiệm vụ, lập khung minh chứng AI | P-01, P-02 |
| 11/12 | Tóm tắt project; dựng khung frontend, đăng nhập, điều hướng theo vai trò (issue #7); đổi giao diện sang tiếng Anh; thêm icon menu | P-03, P-04, P-05 |
| 12/12 | Trang danh sách đề xuất của Requester (issue #8) | P-06 |

## 5. Phần đóng góp: tự làm và AI hỗ trợ

| Hạng mục | Tự làm | AI hỗ trợ | Ghi chú |
| --- | --- | --- | --- |
| Đăng nhập, bố cục, điều hướng | Tự kiểm tra trên trình duyệt với 5 vai trò, đăng nhập sai, truy cập khác quyền và phiên đăng nhập | Khung mã ban đầu (P-04), đổi sang tiếng Anh, icon và màu giao diện (P-05) | |
| Danh sách / form / chi tiết đề xuất | | Trang danh sách đề xuất (P-06) | |
| Hàng chờ duyệt, lịch sử | | | |
| Nhà cung cấp, báo giá, so sánh | | | |
| PO, nhận hàng, bàn giao | | | |
| Dashboard (KPI, bảng, biểu đồ, lọc) | | | |
| Deploy Cloudflare Pages | | | |

## 6. Phản ánh

<!-- Viết cuối kỳ: AI giúp gì, hay sai ở đâu, lần sau dùng khác đi thế nào. -->
