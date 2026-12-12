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
- **Tóm tắt đầu ra:** Dựng `frontend/` bằng React + TypeScript + Vite: trang đăng nhập nối API, lưu phiên đăng nhập, mỗi vai trò có khu vực và menu riêng, vào sai khu vực thì báo 403.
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
- **Tóm tắt đầu ra:** Đổi giao diện sang tiếng Anh, đổi tiêu đề, bỏ chữ "Demo"; thêm icon menu, in đậm tên vai trò; chỉnh màu nền menu và thanh tiêu đề theo góp ý.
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
- **Tóm tắt đầu ra:** Trang "My Requests": bảng đề xuất có lọc theo trạng thái và phân trang. Theo góp ý của Trang, bộ lọc chỉ giữ các trạng thái của bước duyệt nhu cầu.
- **Đánh giá:** Trang My Requests đã có các thông tin cần xem như lý do, trạng thái và ngày cập nhật. Tôi yêu cầu chỉnh bộ lọc để chỉ giữ năm trạng thái liên quan đến bước duyệt nhu cầu của Requester.
- **Kiểm chứng:** Tôi tự đăng nhập bằng tài khoản Requester, mở trang My Requests và lần lượt chọn cả 5 trạng thái trong bộ lọc để xem danh sách hiển thị ra sao với từng trạng thái.
- **Commit/PR:** `08679b2` trên nhánh `feat/issue-8-request-ui`, PR #27.

### P-07 — 12/12/2026 — Issue #8: form tạo đề xuất (New Request)
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Giờ làm giúp t form New Request cho Requester. Form có lý do mua, tên mặt hàng và số lượng. Nối API để bấm Save Draft thì lưu được bản nháp.
- **Prompt tiếp theo:**
  > phần tạo request nên có thêm nút submit nếu người dùng muốn gửi luôn, trước khi submit hiện câu hỏi có chắc chắn muốn submit không
- **Ngữ cảnh đưa cho AI:** Trang danh sách đề xuất đã làm ở P-06; `docs/api-contract.md` và mã backend của Nam Anh (`POST /api/requests`, `POST /api/requests/{id}/lines`).
- **Tóm tắt đầu ra:** Form "New Request" (lý do mua, tên hàng, số lượng) có kiểm tra dữ liệu, nút "Save Draft" lưu bản nháp qua API. Theo góp ý của Trang, thêm nút "Submit" có hộp thoại xác nhận trước khi gửi.
- **Đánh giá:** Tôi giữ nút Save Draft để người dùng có thể lưu và sửa tiếp. Tôi yêu cầu thêm nút Submit để người dùng gửi duyệt ngay từ form, kèm hộp thoại xác nhận để tránh gửi nhầm.
- **Kiểm chứng:** Claude báo đã thử form trống, số lượng bằng 0 và lưu bản nháp có hai mặt hàng, rồi đối chiếu dữ liệu qua API. Ảnh chụp My Requests cho thấy thông báo “Request submitted for approval.” và đề xuất có trạng thái Submitted.
- **Commit/PR:** `7dc75a9` trên nhánh `feat/issue-8-request-ui`, PR #27.

### P-08 — 12/12/2026 — Issue #8: rút gọn bảng My Requests, trang chi tiết đề xuất
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Chỉnh bảng My Requests giúp t còn 3 cột Request, Status và Last updated. Cột Request hiện lý do tối đa 2 dòng. Còn muốn xem đầy đủ và chi tiết thì ấn vào request đó sẽ hiện ra 1 trang chi tiết gồm đầy đủ thông tin
- **Ngữ cảnh đưa cho AI:** Trang danh sách (P-06) và form tạo đề xuất (P-07) đã làm; API `GET /api/requests/{id}` và `GET /api/requests/{id}/history` của Nam Anh.
- **Tóm tắt đầu ra:** Bảng My Requests còn 3 cột, lý do tối đa 2 dòng; bấm vào một dòng mở trang chi tiết gồm lý do đầy đủ, mặt hàng, lịch sử xử lý và ghi chú của Approver.
- **Đánh giá:** Tôi yêu cầu rút bảng My Requests còn ba cột Request, Status và Last updated để dễ đọc. Lý do mua chỉ hiện tối đa hai dòng trên bảng. Khi cần xem đầy đủ, người dùng có thể mở đề xuất để xem lý do, mặt hàng và số lượng.
- **Kiểm chứng:** Claude báo đã kiểm tra trên trình duyệt rằng lý do dài được rút còn hai dòng và bấm vào dòng sẽ mở đúng trang chi tiết. Claude cũng đã thử mở một đề xuất bị trả lại và thấy ghi chú của Approver cùng lịch sử xử lý.
- **Commit/PR:** `7dc75a9` trên nhánh `feat/issue-8-request-ui`, PR #27.

### P-09 — 12/12/2026 — Issue #8: thao tác trên trang chi tiết theo trạng thái
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Phần trang xem chi tiết request, phải tuỳ theo từng status. Nếu ở trạng thái Draft phải cho người dùng tới giao diện tạo request để có thể chỉnh sửa tiếp/ gửi/ cancel draft đó. Ở trạng thái Submitted thì không cho làm gì, chỉ chờ phê duyệt. Trạng thái Returned thì cần cho người dùng sửa lại request để gửi lại cho approver. Ở trạng thái Approved thì không làm gì, cho xem trạng thái đơn hàng/ request. Ở trạng thái Rejected cũng không làm gì.
- **Prompt tiếp theo:**
  > sao không có phần request nào trong trạng thái returned để tôi thử

  > bên cạnh nút continue editing nên để thêm nút xoá ở cạnh luôn
- **Ngữ cảnh đưa cho AI:** Trang chi tiết (P-08) và form tạo đề xuất (P-07); API sửa/xóa đề xuất và dòng hàng của Nam Anh.
- **Tóm tắt đầu ra:** Trang chi tiết hiện khung thao tác theo trạng thái: Draft có nút sửa tiếp và nút xóa bản nháp (nút xóa thêm theo góp ý của Trang); Returned mở form để sửa và gửi lại; Submitted và Rejected chỉ xem; Approved hiện tiến độ xử lý.
- **Đánh giá:** Tôi yêu cầu trang chi tiết hiển thị thao tác phù hợp với từng trạng thái để Requester biết mình có thể làm gì tiếp theo. Với bản nháp, tôi đề nghị đặt nút Delete cạnh Continue editing để có thể xóa ngay trên trang chi tiết.
- **Kiểm chứng:** Tôi tự đăng nhập bằng tài khoản Requester và kiểm tra trang chi tiết ở cả năm trạng thái. Với Draft, tôi thử sửa tiếp, gửi duyệt và xóa bản nháp. Với Returned, tôi thử sửa rồi gửi lại. Với Submitted và Rejected, tôi kiểm tra trang chỉ cho xem. Với Approved, tôi kiểm tra phần tiến độ xử lý.
- **Commit/PR:** `7dc75a9` trên nhánh `feat/issue-8-request-ui`, PR #27.

### P-10 — 12/12/2026 — Issue #8: hàng chờ duyệt nhu cầu của Approver
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Giờ làm hàng chờ duyệt cho Approver nhé
- **Prompt tiếp theo:**
  > phần status này cần gì phải chia ra là need approved và quotation vì trên menu đã chia sẵn ra 2 mục rồi?
- **Ngữ cảnh đưa cho AI:** Các trang của Requester đã làm (P-06 đến P-09); API duyệt, trả lại, từ chối của Nam Anh.
- **Tóm tắt đầu ra:** Trang "Need Approval Queue" liệt kê đề xuất chờ duyệt (lọc được để xem lại đề xuất đã quyết định); trang duyệt có nút Approve, Return, Reject, đều hỏi xác nhận, Return và Reject bắt buộc ghi lý do; Approver không duyệt được đề xuất của chính mình. Theo góp ý của Trang, bộ lọc bỏ trạng thái báo giá vì menu đã có mục Quotation Approval Queue riêng.
- **Đánh giá:** Tôi giữ phần hàng chờ và trang duyệt vì cả ba thao tác duyệt, trả lại và từ chối đều chạy đúng khi tôi tự thử. Lý do giúp Requester hiểu quyết định của Approver. Riêng với đề xuất bị trả lại, ghi chú giúp Requester biết cần sửa gì trước khi gửi lại.
- **Kiểm chứng:** Tôi tự thử luồng giữa Requester và Approver trên trình duyệt. Đề xuất đã gửi xuất hiện trong hàng chờ và mở đúng thông tin. Tôi thử duyệt, trả lại và từ chối trên các đề xuất riêng. Khi trả lại hoặc từ chối, giao diện yêu cầu nhập lý do. Sau khi xác nhận, đề xuất rời hàng chờ và phía Requester hiển thị đúng trạng thái, lý do và lịch sử xử lý. Tôi cũng thử sửa và gửi lại đề xuất bị trả về, thấy đề xuất xuất hiện lại trong hàng chờ. Approver không thể ra quyết định với đề xuất do chính mình tạo.
- **Commit/PR:** `5658102` trên nhánh `feat/issue-8-request-ui`, PR #27.

## 3. Các trường hợp sửa hoặc bác bỏ gợi ý AI

<!-- Đề yêu cầu báo cáo có ít nhất 3 trường hợp cho cả nhóm. Ghi chi tiết để Mạnh lấy vào báo cáo. -->

| # | Prompt liên quan | AI gợi ý gì | Sai/chưa phù hợp ở đâu | Đã sửa thế nào | Commit |
| --- | --- | --- | --- | --- | --- |
| 1 | P-04, P-05 | Giao diện khung ban đầu (P-04): chữ tiếng Việt, tiêu đề "SSI-03 · Mua sắm văn phòng phẩm", tên tài khoản "Demo Approver", menu chỉ có chữ, tên vai trò không nổi bật. Khi chỉnh (P-05), AI đổi nền menu sang màu xanh xám `#e9eef7` | Học phần dùng tiếng Anh; tiêu đề nên là tên đề tài; chữ "Demo" thừa; giao diện quá đơn giản, menu khó nhận biết; màu menu AI chọn hơi tối so với chữ và thanh tiêu đề không cùng màu với menu | Yêu cầu AI: đổi toàn bộ giao diện sang tiếng Anh, tiêu đề thành "Purchase Request and Approval Management System", bỏ chữ "Demo", in đậm tên vai trò, thêm icon cho menu; làm nhạt màu menu sang `#f4f7fc` và cho thanh tiêu đề cùng màu; kiểm tra lại trên trình duyệt | `be9c361` |
| 2 | P-06 | Bộ lọc trạng thái trang danh sách của Requester liệt kê mọi trạng thái backend có, gồm cả trạng thái bước báo giá ("Quotation approved") | Requester chỉ gửi đề xuất về nhu cầu cho Approver; phần giá do Procurement Officer gửi, nên trạng thái báo giá không thuộc màn hình của Requester | Yêu cầu AI chỉ giữ các trạng thái của bước duyệt nhu cầu: Draft, Submitted, Returned – Need change, Approved, Rejected; kiểm tra lại bộ lọc trên trình duyệt | `08679b2` |
| 3 | P-07 | Form New Request chỉ có nút "Save Draft"; muốn gửi duyệt phải lưu nháp rồi gửi ở bước khác | Người dùng thường muốn gửi luôn sau khi điền xong; gửi đi thì không tự sửa được nên cần hỏi lại trước | Yêu cầu AI thêm nút "Submit" và hộp thoại "Submit this request?" hỏi xác nhận trước khi gửi; kiểm tra bấm Cancel không tạo gì, xác nhận thì đề xuất chuyển sang Submitted | `7dc75a9` |
| 4 | P-06, P-08 | Bảng My Requests có 4 cột (lý do, trạng thái, ngày tạo, ngày cập nhật), hiện toàn bộ lý do, không xem được chi tiết một đề xuất | Bảng dài và rối khi lý do dài; không xem được mặt hàng và lịch sử xử lý | Yêu cầu AI chỉ giữ 3 cột Request, Status, Last updated, lý do tối đa 2 dòng, bấm vào dòng mở trang chi tiết đầy đủ; kiểm tra trên trình duyệt | `7dc75a9` |
| 5 | P-08, P-09 | Trang chi tiết chỉ để xem, giống nhau cho mọi trạng thái | Requester cần sửa tiếp/gửi/xóa bản nháp và sửa đề xuất bị trả lại để gửi lại; các trạng thái khác chỉ xem | Yêu cầu AI hiện thao tác theo trạng thái (Draft, Returned được sửa; Submitted, Approved, Rejected chỉ xem; Approved có tiến độ); kiểm tra từng trạng thái trên trình duyệt | `7dc75a9` |
| 6 | P-10 | Bộ lọc của Need Approval Queue có cả "Need approved" và "Quotation approved" | Menu đã tách Need Approval Queue và Quotation Approval Queue, nên trạng thái báo giá ở đây là thừa | Yêu cầu AI chỉ giữ Waiting for approval, Approved, Returned, Rejected; kiểm tra lại bộ lọc trên trình duyệt | `5658102` |

## 4. Dòng thời gian

| Ngày | Việc đã làm | Phần có AI hỗ trợ (mã prompt) |
| --- | --- | --- |
| 10/12 | Tổng hợp nhiệm vụ, lập khung minh chứng AI | P-01, P-02 |
| 11/12 | Tóm tắt project; dựng khung frontend, đăng nhập, điều hướng theo vai trò (issue #7); đổi giao diện sang tiếng Anh; thêm icon menu | P-03, P-04, P-05 |
| 12/12 | Các trang đề xuất của Requester; hàng chờ duyệt của Approver (issue #8) | P-06, P-07, P-08, P-09, P-10 |

## 5. Phần đóng góp: tự làm và AI hỗ trợ

| Hạng mục | Tự làm | AI hỗ trợ | Ghi chú |
| --- | --- | --- | --- |
| Đăng nhập, bố cục, điều hướng | Tự kiểm tra trên trình duyệt với 5 vai trò, đăng nhập sai, truy cập khác quyền và phiên đăng nhập | Khung mã ban đầu (P-04), đổi sang tiếng Anh, icon và màu giao diện (P-05) | |
| Danh sách / form / chi tiết đề xuất | | Trang danh sách đề xuất (P-06), form tạo đề xuất (P-07), trang chi tiết (P-08) | |
| Hàng chờ duyệt, lịch sử | | Hàng chờ và trang duyệt của Approver (P-10); lịch sử xử lý (P-08) | |
| Nhà cung cấp, báo giá, so sánh | | | |
| PO, nhận hàng, bàn giao | | | |
| Dashboard (KPI, bảng, biểu đồ, lọc) | | | |
| Deploy Cloudflare Pages | | | |

## 6. Phản ánh

<!-- Viết cuối kỳ: AI giúp gì, hay sai ở đâu, lần sau dùng khác đi thế nào. -->
