# Minh chứng sử dụng AI — Trang (Frontend/Tích hợp)

> Ghi ngay sau mỗi lần dùng AI. Không dán mật khẩu, token, API key, connection string hoặc dữ liệu cá nhân vào prompt hay vào file này.

## 1. Công cụ AI đã dùng

| Công cụ | Model | Mục đích | Thời gian dùng |
| --- | --- | --- | --- |
| Claude Code (ứng dụng desktop) | Claude Opus 5.5 | Dựng giao diện React + TypeScript, nối API, chỉnh theo góp ý và hỗ trợ kiểm thử | Từ 10/12/2026 |
| Codex (ứng dụng desktop) | Model chưa ghi nhận | Rà mã, chạy build và test, kiểm tra bản deploy và cập nhật nhật ký | Trong giai đoạn frontend và tích hợp |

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

### P-11 — 13/12/2026 — Issue #8: hàng chờ duyệt báo giá của Approver
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Giờ làm Quotation Approval Queue cho Approver nhé
- **Prompt tiếp theo:**
  > phần quotation chỉ có PO mới dc gửi thôi
  > vậy sao phần requested by vẫn ghi là requester
- **Ngữ cảnh đưa cho AI:** Hàng chờ duyệt nhu cầu (P-10); API báo giá, xác nhận ngân sách và duyệt báo giá của Nam Anh.
- **Tóm tắt đầu ra:** Trang "Quotation Approval Queue" liệt kê đề xuất ở bước báo giá kèm tiến độ (đang thu báo giá, chờ Finance, sẵn sàng duyệt); trang duyệt có bảng so sánh báo giá và nút duyệt báo giá Finance đã xác nhận, có hỏi xác nhận. Theo góp ý của Trang, hàng chờ chỉ hiện đề xuất PO đã gửi đủ báo giá. Cột "Requested by" đổi thành "Quotations from", hiện PO đã gửi báo giá.
- **Đánh giá:** Tôi muốn Approver chỉ thấy bộ báo giá sau khi nhân viên mua sắm chủ động gửi. Tôi yêu cầu đổi Requested by thành Quotations from để phân biệt người đề xuất mua với người gửi báo giá.
- **Kiểm chứng:** Tôi đã xem hàng chờ và phát hiện cột Requested by vẫn hiện người lập đề xuất. Luồng gửi từ màn Procurement Officer sang hàng chờ của Approver còn chờ API gửi duyệt riêng.
- **Commit/PR:** Không commit; đã bỏ theo quyết định của nhóm (Approver chỉ duyệt nhu cầu).

### P-12 — 13/12/2026 — Issue #9: danh sách đề xuất cần báo giá của Procurement Officer
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > tạm thời bỏ qua phần quotation của approver. Giờ t muốn làm từ phía Procurement Officer trước. Bước này làm giúp t màn hình danh sách đề xuất đã được duyệt nhu cầu, để nhân viên mua sắm chọn một đề xuất và bắt đầu nhập báo giá. Làm tới danh sách thôi nhé.
- **Prompt tiếp theo:**
  > Đổi tiêu đề Quotations thành Approved Requests, đổi  status need quotation thành Quotation progress và bỏ cột Need approved cho dễ đọc.
  > phần status thêm cái All đi
  > Đổi bộ lọc thành `Quotation progress`. Dùng `All`, `Not started`, `In progress` và `Ready to compare`. Trên từng dòng, hiện `1 quotation` hoặc `2 quotations` cho dễ đọc hơn `2 of 2–3`.
- **Ngữ cảnh đưa cho AI:** Ảnh chụp issue #9 (FE-03); các trang danh sách đã làm cho Requester và Approver; API danh sách đề xuất và báo giá của Nam Anh.
- **Tóm tắt đầu ra:** Trang "Quotations" của Procurement Officer liệt kê đề xuất đã duyệt nhu cầu, kèm số báo giá đã nhập và thời điểm duyệt; bấm một dòng mở trang nhập báo giá (chưa làm, đang là trang giữ chỗ). Theo góp ý của Trang, đổi tiêu đề thành "Approved Requests", bộ lọc thành "Quotation progress" và bỏ cột thời điểm duyệt. Sau đó bộ lọc đổi thành "Quotation progress" (All, Not started, In progress, Ready to compare) và mỗi dòng ghi số báo giá, ví dụ "2 quotations".
- **Đánh giá:** Tôi chọn tiêu đề Approved Requests và bỏ cột thời điểm duyệt để bảng gọn hơn. Tôi muốn giữ nhãn Status cho đồng bộ với các màn trước và hiển thị số báo giá bằng chữ, ví dụ 2 quotations, để dễ đọc.
- **Kiểm chứng:** Tôi mở màn Approved Requests và thấy tiêu đề đã đổi, cột Need approved đã được bỏ. Khi xem ảnh giao diện, tôi thấy nhãn số báo giá vẫn còn dạng 1 of 2–3 và 2 of 2–3, nên tôi góp ý đổi cách hiển thị.
- **Commit/PR:** `c0beaa3` trên nhánh `feat/issue-9-quotation-ui`.

### P-13 — 13/12/2026 — Issue #9: nhập và so sánh báo giá của Procurement Officer
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > T muốn làm phần báo giá theo luồng này nhé:
  >
  > 1. Procurement Officer mở danh sách Approved Requests, chọn một đề xuất đã được duyệt nhu cầu, rồi nhập và lưu 2–3 báo giá ngay trong đề xuất đó.
  > 2. Khi đủ báo giá, PO vào Compare Quotations để so sánh nhà cung cấp, tiền hàng, thuế, phí giao, tổng tiền và thời gian giao. Nếu API có bước gửi duyệt riêng thì đặt nút Send for Approval ở cuối bảng. Nếu API tự đưa đề xuất vào hàng chờ khi đủ báo giá thì hiện Waiting for quotation approval.
  > 3. Approver mở Quotation Approval, xem bộ báo giá gắn với đề xuất đó và chọn một báo giá để duyệt. Chỉ Approver có quyền duyệt.
  > 4. Sau khi báo giá được duyệt, Procurement Officer mới lập Purchase Order từ báo giá đã chọn.
  >
  > Dùng lại đề xuất đã có xuyên suốt luồng này. Trước mắt làm phía Procurement Officer đến hết bước nhập và so sánh báo giá để t xem trước nhé.
- **Prompt tiếp theo (kèm ảnh mockup):**
  > Màn Enter Quotations chia hai bên để Procurement Officer vừa nhập giá vừa đối chiếu đề xuất:
  >
  > * Bên trái: Lý do mua, người đề xuất, mặt hàng và số lượng đã duyệt. Bên dưới là các báo giá đã lưu, mỗi báo giá hiện tên nhà cung cấp và tổng tiền.
  > * Bên phải: Chọn nhà cung cấp, nhập ngày hết hiệu lực, thời gian giao, đơn giá từng mặt hàng, thuế và phí giao. Tên hàng và số lượng lấy từ đề xuất đã duyệt. Tổng tiền hiện ngay để kiểm tra trước khi bấm Save Quotation.
  >
  > Mỗi lần lưu là một báo giá của một nhà cung cấp. Khi có 2–3 báo giá thì chuyển sang bước so sánh.
- **Prompt tiếp theo:**
  > T muốn PO chủ động gửi duyệt sau khi so sánh xong. Thêm nút Send for Quotation Approval ở cuối màn Compare Quotations, chỉ cho gửi khi có đủ 2–3 báo giá. Gửi cả bộ báo giá của đề xuất hiện tại để Approver xem và chọn.
  > Nhóm tôi quyết định cho Approver duyệt phần nhu cầu thôi, xoá phần Quotation Approval Queue đi. Khi PO báo giá và ấn nút gửi thì chuyển qua cho FO so sánh với ngân sách hiện tại của công ty để duyệt. Sau khi được duyệt giá thì PO đặt hàng
  > Giữ Compare Quotations là nút mở bảng so sánh cho PO. Trong bảng đó, thêm nút riêng Send to Finance for Approval để PO chủ động gửi bộ báo giá sau khi xem xong.
  > làm nút thôi, Nam Anh đang làm backend phần đó, tí xong tôi sẽ báo bạn
- **Ngữ cảnh đưa cho AI:** Trang Approved Requests (P-12); API nhà cung cấp, thêm/xóa/so sánh báo giá của Nam Anh.
- **Tóm tắt đầu ra:** Trang báo giá của từng đề xuất cho PO thêm (có xem trước tổng tiền) và xóa 2–3 báo giá; trang Compare Quotations so sánh tiền hàng, thuế, phí giao, tổng và thời gian giao. API không có bước gửi duyệt nên trang hiện bước đang chờ (Finance xác nhận ngân sách, rồi Approver duyệt). Theo mockup của Trang, trang Enter Quotations chia hai cột: đề xuất đã duyệt và báo giá đã lưu bên trái, form thêm báo giá có tổng tiền tức thời bên phải. AI báo backend chưa có bước gửi duyệt nên chưa thêm nút gửi. Theo quyết định của nhóm, bỏ Quotation Approval Queue của Approver; báo giá do Finance duyệt theo ngân sách. Cuối bảng so sánh có nút "Send to Finance for Approval" (có hỏi xác nhận); nút chờ API gửi của Nam Anh.
- **Đánh giá:** Tôi chọn bố cục hai cột để vừa nhập giá vừa đối chiếu mặt hàng và số lượng đã duyệt. Sau khi so sánh, tôi muốn nhân viên mua sắm chủ động gửi cả bộ báo giá cho Approver. Bước gửi còn chờ backend.
- **Kiểm chứng:** Tôi đã xem màn Compare Quotations với hai báo giá. Màn hình hiển thị thời gian giao, thông tin báo giá có tổng thấp nhất và báo giá giao nhanh nhất. Tôi thấy các cột bên phải bị khuất và màn hình đang hiện Waiting for finance check. Tôi chưa thể thử thao tác gửi duyệt vì backend chưa có API riêng.
- **Commit/PR:** `c0beaa3` trên nhánh `feat/issue-9-quotation-ui`.

### P-14 — 13/12/2026 — Issue #9: nối nút gửi báo giá cho Finance
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Nam Anh xong backend rồi, nối nút gửi đi
- **Ngữ cảnh đưa cho AI:** Nhánh `main` có API mới của Nam Anh (`POST /api/requests/{id}/quotations/submit`, trạng thái `QuotationSubmitted`, Finance trả lại/duyệt báo giá); nút Send to Finance for Approval (P-13).
- **Tóm tắt đầu ra:** AI gộp `main` vào nhánh, nối nút với API gửi thật và thêm hai trạng thái mới. Sau khi gửi, trang hiện "Sent to finance" kèm người gửi và thời điểm, và khóa thêm/xóa báo giá. Khi Finance trả lại, trang hiện "Returned by finance" kèm lý do, cho PO sửa và gửi lại. Nút gửi bị tắt khi có báo giá hết hạn. Danh sách Approved Requests có thêm bộ lọc và nhãn "Sent to finance", "Returned by finance", "Quotation approved". Trang duyệt nhu cầu của Approver vẫn hiện "Approved" cho các đề xuất này.
- **Đánh giá:** Việc tách nút Compare Quotations khỏi nút gửi giúp Procurement Officer tự xem lại báo giá trước khi quyết định chuyển cho Finance. Khóa sửa sau khi gửi giúp bộ báo giá đang chờ duyệt giữ nguyên.
- **Kiểm chứng:** Tôi tự thử gửi bộ báo giá từ màn Compare Quotations bằng tài khoản Procurement Officer.
- **Commit/PR:** `0033e19` trên nhánh `feat/issue-9-quotation-ui`.

### P-15 — 13/12/2026 — Issue #9: màn duyệt báo giá của Finance Officer
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t màn chi tiết duyệt giá của Finance Officer. Khi bấm một đề xuất trong hàng chờ, cho FO xem các báo giá, tổng tiền từng báo giá và ngân sách còn lại để đối chiếu, rồi chọn báo giá và bấm Approve Quotation. Dùng API nếu đã có. Nếu chưa có thì dùng dữ liệu mẫu để xem giao diện và để nút duyệt chưa bấm được. Lượt này chỉ làm màn chi tiết thôi nhé.
- **Ngữ cảnh đưa cho AI:** API báo giá của Nam Anh (`financial-check`, `approve` cho Finance); bảng báo giá dùng chung của PO.
- **Tóm tắt đầu ra:** Màn Review Quotations tại `/finance/quote-queue/:id`: thông tin đề xuất và người gửi báo giá, thẻ Budget Check (ngân sách còn lại, báo giá đang chọn, còn lại sau khi duyệt), bảng báo giá rẻ nhất trước có nút chọn và nhãn "Over budget". Nút Approve Quotation có hỏi xác nhận, gọi API kiểm tra ngân sách rồi API duyệt. Nếu vượt ngân sách hoặc hạn mức thì backend trả bộ báo giá về cho PO và trang báo lý do. Backend chưa có API đọc ngân sách còn lại nên số ngân sách là dữ liệu mẫu, có nhãn "Sample data"; nút duyệt vẫn bấm được vì API duyệt đã có và backend tự đối chiếu với ngân sách thật.
- **Đánh giá:** Màn chi tiết cho Finance xem các báo giá cùng chỗ với phần ngân sách để đối chiếu trước khi chọn. Số ngân sách trên màn là dữ liệu mẫu, nên cần API đọc ngân sách thật để Finance dựa vào số hiển thị khi quyết định.
- **Kiểm chứng:** Tôi tự mở chi tiết báo giá bằng tài khoản Finance Officer và thử thao tác duyệt. Codex đối chiếu mã và xác nhận số ngân sách hiển thị có nhãn Sample data.
- **Commit/PR:** `18875c5` trên nhánh `feat/issue-9-quotation-ui`.

### P-16 — 13/12/2026 — Issue #9: hàng chờ duyệt báo giá của Finance Officer
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > (kèm ảnh mục Quotation Approval Queue còn trống) sao tôi vào thử không có gì
  > làm tiếp trang hàng chờ cho Finance đi
- **Ngữ cảnh đưa cho AI:** Màn Review Quotations (P-15); API danh sách đề xuất lọc theo trạng thái, danh sách báo giá và lịch sử.
- **Tóm tắt đầu ra:** AI giải thích mục menu còn trống vì lượt trước mới làm màn chi tiết. Trang Quotation Approval Queue tại `/finance/quote-queue` liệt kê đề xuất PO đã gửi báo giá: người đề xuất, số báo giá, tổng thấp nhất (hoặc tổng của báo giá đã duyệt), người gửi và thời điểm gửi. Bộ lọc Status: Waiting for approval (mặc định), Approved, All. Bấm một dòng mở màn Review Quotations.
- **Đánh giá:** Hàng chờ bổ sung bước còn thiếu để Finance mở được màn chi tiết từ menu. Bộ lọc mặc định ưu tiên các đề xuất đang chờ duyệt và vẫn cho xem lại các đề xuất đã duyệt.
- **Kiểm chứng:** Tôi tự mở hàng chờ bằng tài khoản Finance Officer và kiểm tra đề xuất vừa gửi từ Procurement Officer trước khi vào màn chi tiết.
- **Commit/PR:** `18875c5` trên nhánh `feat/issue-9-quotation-ui`.

### P-17 — 13/12/2026 — Issue #9: màn Create Purchase Order của Procurement Officer
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t màn Create Purchase Order cho Procurement Officer. Chỉ cho vào màn này sau khi FO duyệt báo giá. Hiện sẵn nhà cung cấp, mặt hàng, số lượng và tổng tiền từ báo giá đã duyệt, rồi cho bấm Create Purchase Order để lưu qua API. Nếu API chưa có thì dựng giao diện trước và để nút chưa bấm được.
- **Ngữ cảnh đưa cho AI:** API đơn hàng của Nam Anh (`POST`/`GET /api/requests/{id}/order`); báo giá đã được Finance duyệt.
- **Tóm tắt đầu ra:** Màn Create Purchase Order tại `/procurement/quotations/:id/order`, mở từ nút "Create Purchase Order" trong khung "Quotation approved". Trước khi Finance duyệt, màn chỉ báo "Waiting for finance approval", không có nút. Sau khi duyệt, màn hiện sẵn mặt hàng, số lượng, nhà cung cấp, thời gian giao, người duyệt và tổng tiền (tiền hàng, thuế, phí giao); nút Create Purchase Order có hỏi xác nhận và lưu qua API thật. Sau khi tạo, màn hiện đơn đã lưu kèm đơn giá từng dòng; danh sách Approved Requests có thêm bộ lọc và nhãn "Order created". API báo giá không trả đơn giá từng dòng nên bản xem trước chỉ có số lượng và tổng tiền.
- **Đánh giá:** Tôi muốn tạo đơn từ báo giá đã được Finance duyệt để Procurement Officer có sẵn nhà cung cấp, mặt hàng, số lượng và tổng tiền.
- **Kiểm chứng:** Tôi mở đề xuất đã được duyệt giá và thấy báo giá được chọn cùng nút Create Purchase Order.
- **Commit/PR:** `18875c5` trên nhánh `feat/issue-9-quotation-ui`.

### P-18 — 13/12/2026 — Issue #9: Purchase Orders và form tạo đơn dùng chung
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Sửa giúp t hai màn của Procurement Officer nhé:
  >
  > 1. Trang báo giá đã được Finance duyệt: Ẩn khung Add Supplier Quotation và nút Compare quotations. Giữ Saved Quotations để xem lại các báo giá, đánh dấu báo giá đã duyệt và để Create Purchase Order làm nút chính.
  > 2. Trang Purchase Orders: Thêm nút New Purchase Order. Khi bấm, cho chọn đề xuất đã được Finance duyệt giá và chưa có đơn hàng. Sau đó mở form Create Purchase Order hiện có, tự điền nhà cung cấp, mặt hàng, số lượng và giá từ báo giá đã duyệt.
  >
  > Cả hai chỗ dùng chung form và API tạo đơn. Tạo thành công thì mở chi tiết đơn vừa tạo. Dù tạo từ trang báo giá hay từ menu Purchase Orders, đơn đều phải xuất hiện trong cùng danh sách và vẫn thấy sau khi tải lại trang. Đề xuất đã có đơn thì bỏ khỏi danh sách chọn để tránh đặt trùng.
- **Ngữ cảnh đưa cho AI:** Màn Create Purchase Order (P-17); API đơn hàng (`POST`/`GET /api/requests/{id}/order`) và API xuất XML báo giá (QA-03).
- **Tóm tắt đầu ra:** Trang báo giá đã được Finance duyệt chỉ còn Approved Request và Saved Quotations (báo giá đã duyệt có nhãn "Approved"), với nút chính Create Purchase Order; khi đã có đơn thì nút thành View purchase order. Menu Purchase Orders có danh sách đơn đọc từ API (số đơn, đề xuất, nhà cung cấp, tổng tiền, người tạo, trạng thái) và nút New Purchase Order. Nút này cho chọn đề xuất đã duyệt giá, chưa có đơn, rồi mở form Create Purchase Order dùng chung với trang báo giá. Form tự điền nhà cung cấp, mặt hàng, số lượng và đơn giá; đơn giá đọc từ API xuất XML vì API báo giá chỉ trả tổng tiền. Tạo xong mở chi tiết đơn tại `/procurement/orders/:id`. Màn tạo đơn chuyển từ `/procurement/quotations/:id/order` sang `/procurement/orders/new`.
- **Đánh giá:** Tôi yêu cầu dùng chung form cho hai lối vào để có thể tạo đơn ngay từ đề xuất hoặc từ menu Purchase Orders. Danh sách chọn chỉ cần hiện đề xuất đã duyệt giá và chưa có đơn.
- **Kiểm chứng:** Tôi tạo đơn thành công từ cả hai chỗ: trang đề xuất đã duyệt giá và menu Purchase Orders. Sau khi tải lại danh sách Purchase Orders, tôi vẫn thấy các đơn vừa tạo.
- **Commit/PR:** `18875c5` trên nhánh `feat/issue-9-quotation-ui`.

### P-19 — 14/12/2026 — Issue #9: Back/Cancel của form tạo đơn và bảng Items
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > 1. Chỉnh màn Create Purchase Order giúp t. Back và Cancel quay về đúng nơi đã mở form: từ request thì về request đó, từ menu Purchase Orders thì về danh sách đơn. Tạo thành công thì vẫn mở chi tiết đơn vừa tạo.
  >
  >
  > 2. Phần Items trong Create đang có hai lớp khung. Giữ tiêu đề Items và bảng mặt hàng, bỏ viền bo quanh bảng bên trong. Giữ nguyên các cột và dữ liệu hiện có.
- **Prompt tiếp theo (kèm ảnh màn Create Purchase Order):**
  > khi ấn vào nút new purchase order thì hiện ra danh sách các request đã được duyệt và chưa tạo order rồi thì khi chọn 1 trong những request đó rồi thì không cần choose another request nữa, nếu người dùng muốn chọn request khác thì back về màn hình danh sách các request đã được duyệt và chưa tạo order là được mà
  > (kèm ảnh) để tên là nút back thôi
  > (kèm ảnh) vẫn 2 khung item mà? ý tôi là chỉ cần để bảng ở trong kia thôi
- **Ngữ cảnh đưa cho AI:** Form Create Purchase Order dùng chung (P-18).
- **Tóm tắt đầu ra:** Form ghi lại nơi mở trên đường dẫn (`from=request` khi mở từ trang báo giá). Mở từ đề xuất thì link trở về là "Back to Request" và Cancel về trang báo giá của đề xuất đó; mở từ menu Purchase Orders thì Cancel về danh sách đơn. Theo góp ý của Trang, bỏ link "Choose another request": sau khi chọn đề xuất, "Back to Approved Requests" đưa về danh sách đề xuất đã duyệt giá, chưa có đơn để chọn lại. Link trở về trên màn này chỉ ghi "Back". Thêm nút Cancel cạnh Create Purchase Order. Tạo thành công vẫn mở chi tiết đơn. Bảng Items nằm thẳng trong thẻ, sát mép, ngay dưới tiêu đề Items (không còn khung và nền đầu bảng thứ hai); giữ cột và dữ liệu.
- **Đánh giá:** Tôi yêu cầu Back quay về đúng nơi cần tiếp tục, bỏ Choose another request và bỏ lớp khung thừa quanh bảng Items.
- **Kiểm chứng:** Tôi thử mở form từ đề xuất và phát hiện Back đang dẫn về danh sách Purchase Orders. Tôi cũng gửi ảnh bảng Items để Claude chỉnh bố cục. Sau khi sửa, tôi thử lại Back và Cancel từ cả hai lối vào và thấy mỗi nút đều quay về đúng chỗ.
- **Commit/PR:** `18875c5` trên nhánh `feat/issue-9-quotation-ui`.

### P-20 — 14/12/2026 — Issue #9: phần cuối màn Create Purchase Order
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Chỉnh phần cuối màn Create Purchase Order giúp t. Bỏ khoảng trắng thừa trong khung, đặt lời nhắc ngay trên hai nút Cancel và Create Purchase Order. Giữ nguyên nội dung lời nhắc và chức năng của hai nút nhé.
- **Prompt tiếp theo:**
  > tôi nghĩ cho lời nhắc này vào khi ấn Create Purchase Order chứ không cần cho vào trang này đâu
  > (kèm ảnh link "View the request’s quotations" ở chi tiết đơn) cho thành 1 nút đi
- **Ngữ cảnh đưa cho AI:** Form Create Purchase Order dùng chung (P-18, P-19).
- **Tóm tắt đầu ra:** AI tìm ra khoảng trắng do lời nhắc bị kéo cao khi khung xếp dọc (khung cao gần 375px). Khung cuối có bố cục riêng: lời nhắc ngay trên hai nút Cancel và Create Purchase Order; khung còn khoảng 120px. Nội dung lời nhắc và chức năng hai nút giữ nguyên. Sau đó, theo ý Trang, lời nhắc chuyển vào hộp thoại xác nhận khi bấm Create Purchase Order; cuối trang chỉ còn hai nút. Ở trang chi tiết đơn, link "View the request’s quotations" thành nút phụ (viền xanh, có biểu tượng) ở cuối trang.
- **Đánh giá:** Tôi chuyển lời nhắc vào hộp thoại xác nhận để người dùng đọc ngay trước khi tạo đơn. Tôi giữ nút tra cứu báo giá ở cuối chi tiết đơn.
- **Kiểm chứng:** Tôi bấm Create Purchase Order và thấy lời nhắc trong hộp thoại xác nhận. Khi bấm Cancel, hộp thoại đóng và đơn chưa được tạo. Tôi cũng mở trang đề xuất qua nút tra cứu ở chi tiết đơn và thấy báo giá đã duyệt cùng nút View purchase order.
- **Commit/PR:** `18875c5` trên nhánh `feat/issue-9-quotation-ui`.

### P-21 — 14/12/2026 — Return và Reject báo giá cho Finance
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t nút Return và Reject cho Finance
- **Prompt tiếp theo:**
  > Là giờ Finance từ chối/ trả lại thì cả PO và Finance đều không xem được đề xuất đó nữa à
  > Nam Anh sửa rồi, kiểm tra lại
  > (kèm ảnh bộ lọc Status của Quotation Approval Queue) danh sách này cũng phải hiện những quotation bị trả về chứ
- **Ngữ cảnh đưa cho AI:** Màn Review Quotations của Finance (P-15); API `POST /api/requests/{id}/quotations/return` và `/reject` của Nam Anh (bắt buộc lý do).
- **Tóm tắt đầu ra:** Màn Review Quotations có thêm hai nút Reject và Return to procurement cạnh Approve Quotation, dùng được cả khi chưa chọn báo giá. Mỗi nút mở hộp thoại bắt buộc ghi lý do (tối đa 1000 ký tự): Return đưa đề xuất về PO để sửa và gửi lại, Reject kết thúc đề xuất. Xong thì về Quotation Approval Queue kèm thông báo, vì backend không cho Finance xem đề xuất đã trả lại hoặc bị từ chối. AI chỉ ra backend cũng không cho PO xem đề xuất bị Finance từ chối. Sau khi Nam Anh sửa backend (PR #32), AI gộp `main`, chạy lại backend và kiểm tra theo từng vai trò: PO và Finance xem được đề xuất bị Finance từ chối kèm lý do; đề xuất bị Approver từ chối vẫn ẩn; Finance vẫn không xem đề xuất đã trả lại cho tới khi PO gửi lại. Phía Finance thêm bộ lọc Rejected ở hàng chờ, nhãn Rejected màu đỏ và khung "Rejected by finance" kèm lý do ở màn Review Quotations. Theo yêu cầu của Trang (có hỏi trước vì backend là phần của Nam Anh), AI sửa backend cho Finance xem (chỉ đọc) đề xuất đã trả lại, sửa test `OrderFlowTests` (trước đó kiểm tra Finance không xem được) và `docs/api-contract.md`; hàng chờ có thêm bộ lọc và nhãn "Returned to procurement". 29 test backend chạy qua.
- **Đánh giá:** Tôi yêu cầu thêm Return và Reject để Finance xử lý báo giá ngay trên màn duyệt. Tôi cũng đề nghị giữ các đề xuất đã trả lại và từ chối trong hàng chờ để Finance có thể xem lại quyết định và lý do.
- **Kiểm chứng:** Tôi tự thử cả Return và Reject bằng tài khoản Finance Officer. Sau mỗi thao tác, tôi đăng nhập bằng Finance Officer và Procurement Officer để xem lại đề xuất. Cả hai vai trò đều xem được lý do trả lại hoặc từ chối. Claude cũng báo đã chạy qua 29 test backend ở lượt này.
- **Commit/PR:** `e150c11`

### P-22 — 14/12/2026 — Danh mục sản phẩm cho Requester và nhà cung cấp theo danh mục cho PO
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > 1. Nghiệp vụ của Requester: Sửa thêm mục danh mục sản phẩm, sẽ có vài danh mục sản phẩm ví dụ danh mục về giấy/bút/ghim.., danh mục về bàn/ghế..., danh mục về bàn phím/chuột/usb... bạn hãy gợi ý thêm cho tôi vài danh mục và cụ thể hóa xem từng danh mục có những mặt hàng gì, thêm một mục other cho phép Requester nhập. Nếu Requester chọn danh mục trước thì phần chọn item sẽ được chọn nhưng item trong danh mục đó (nếu không có thì chọn Other). Nếu Requester lựa chọn mặt hàng trước thì sẽ ánh xạ sang danh mục hàng tương ứng, nếu nhập hàng không có trong danh mục thì sẽ ánh xạ vào mục other, yêu câu Requester nhập vào other.
  > 2. Nghiệp vụ của PO:  PO sẽ có danh sách các nhà cung cấp tương ứng với từng danh mục sản phẩm, mỗi danh mục sản phẩm có tổi thiểu 3 nhà cung cấp. khi PO chọn nhà cung cấp cho từng danh mục hàng.
- **Prompt tiếp theo:**
  > ví dụ requester yêu cầu giấy,bút,bàn,ghế,mực in thì chia thành 3 danh mục. Rồi PO sẽ báo 2-3 giá cho từng danh mcuj
  > Sửa cả frontend và backend giúp t theo luồng này nhé:
  >
  > * Mỗi đề xuất chọn đúng một Category, rồi thêm được nhiều mặt hàng. Mỗi mặt hàng có số lượng riêng.
  > * Nếu chọn một danh mục cụ thể, ô Item chỉ hiện mặt hàng thuộc danh mục đó và lựa chọn Other. Ví dụ, chọn Computer Accessories mà không thấy Laptop stand thì chọn Other ở ô Item để nhập tên hàng. Đề xuất vẫn thuộc Computer Accessories.
  > * Nếu chọn Other ở ô Category, mỗi dòng hàng hiện ngay ô nhập tên tự do và ô số lượng. Requester chỉ cần chọn Other một lần ở cấp danh mục.
  > * Mỗi nhà cung cấp thuộc đúng một danh mục. Chuẩn bị 3–5 nhà cung cấp mẫu cho mỗi danh mục, kể cả Other.
  > * Sau khi Approver duyệt nhu cầu, ô Supplier trên form báo giá của Procurement Officer chỉ hiện nhà cung cấp cùng danh mục với đề xuất.
  >
  > Backend lưu danh mục ở cấp đề xuất, kiểm tra mặt hàng có sẵn thuộc đúng danh mục và từ chối báo giá nếu nhà cung cấp khác danh mục. Làm xong chỉ t cách thử cả hai trường hợp Other và bộ lọc nhà cung cấp nhé.
- **Ngữ cảnh đưa cho AI:** Form New Request của Requester (P-07); form thêm báo giá của PO (P-13); bảng `RequestLine` và `Supplier` của backend.
- **Tóm tắt đầu ra:** AI đọc code và chỉ ra mặt hàng hiện chỉ là ô nhập tự do, nhà cung cấp chưa gắn danh mục, nên cần sửa backend (phần của Nam Anh). AI gợi ý 6 danh mục kèm mặt hàng mẫu và mục Other, cùng 3 nhà cung cấp mẫu cho mỗi danh mục, rồi hỏi Trang trước khi làm: có sửa backend không, và một đề xuất được nhiều danh mục hay chỉ một. Trang chọn một đề xuất có nhiều danh mục, PO báo 2–3 giá cho từng danh mục. AI chỉ ra lựa chọn này kéo theo thay đổi ở bước Finance duyệt, ngân sách, đơn hàng và nhận hàng, rồi hỏi tiếp cách Finance duyệt và cách tạo đơn hàng. Sau đó Trang chốt luồng đơn giản hơn: mỗi đề xuất một danh mục. AI sửa backend (phần của Nam Anh, Trang yêu cầu): thêm bảng danh mục, mặt hàng có sẵn và 23 nhà cung cấp mẫu (3–5 mỗi danh mục, kể cả Other) qua migration `ProductCategories`; đề xuất lưu danh mục, dòng hàng lưu mặt hàng có sẵn hoặc tên tự nhập (Other); backend từ chối mặt hàng khác danh mục, đổi danh mục khi còn mặt hàng của danh mục cũ, và báo giá (kể cả nhập XML) từ nhà cung cấp khác danh mục; nhà cung cấp cũ được xếp vào Other. Frontend: form đề xuất có ô Category, mỗi dòng có ô Item lọc theo danh mục kèm Other (hiện ô nhập tên), chọn Other ở Category thì chỉ có ô nhập tên; đổi danh mục khi đã chọn mặt hàng thì hỏi trước. Form báo giá của PO chỉ hiện nhà cung cấp cùng danh mục; trang chi tiết của các vai trò hiện Category. Thêm 3 test backend (32 test chạy qua), cập nhật `docs/api-contract.md`, kiểm tra trên trình duyệt cả hai trường hợp Other, đổi danh mục và bộ lọc nhà cung cấp.
- **Đánh giá:** Tôi chốt một danh mục cho mỗi đề xuất, nhiều mặt hàng trong cùng danh mục và một danh mục cho mỗi nhà cung cấp. Hai lựa chọn Other giúp nhập mặt hàng ngoài danh sách mà vẫn giữ đúng danh mục khi đã biết nhóm hàng.
- **Kiểm chứng:** Tôi tự thử ba trường hợp: chọn nhiều mặt hàng có sẵn trong Stationery, nhập Laptop stand qua Other ở ô Item của Computer Accessories, và nhập tên hàng trực tiếp khi Category là Other. Tôi kiểm tra bản nháp khi mở lại, duyệt nhu cầu bằng Approver, rồi mở form báo giá bằng Procurement Officer và thấy danh sách nhà cung cấp khớp với danh mục của từng đề xuất.
- **Commit/PR:** `9c5f00f`

### P-23 — 14/12/2026 — Dòng Other gọn một hàng và giữ bộ lọc hàng chờ của Approver
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > (kèm ảnh dòng Other với ô nhập tên nằm dưới, và ảnh Need Approval Queue) Sửa cho tôi những phần sau:
  >
  > 1. Khi chọn Other ở item để nhập tên thì chỉ cần để 1 dòng Gồm Other: tên item nhập.
  > 2. Ở màn hình danh sách cần duyệt của approver, khi tôi chọn status khác: ví dụ như all status và ấn vào xem chi tiết thì khi back lại vẫn ở all status chứ không phải nhảy về status waiting
- **Prompt tiếp theo:**
  > (kèm ảnh Quotation Approval Queue của Finance) màn hình danh sách cần duyệt này của finance tôi cũng muốn giữ nguyên status khi back lại giống của approver bạn đã sửa
- **Ngữ cảnh đưa cho AI:** Form đề xuất có danh mục (P-22); Need Approval Queue và màn duyệt của Approver (P-10, P-11).
- **Tóm tắt đầu ra:** Chọn Other ở ô Item thì ô chọn thu gọn thành "Other:" và ô nhập tên nằm ngay bên cạnh trên cùng một dòng (vẫn đổi lại được mặt hàng khác). Bộ lọc của Need Approval Queue vốn đã lưu trên URL nhưng nút Back ở màn duyệt luôn về hàng chờ mặc định; AI cho hàng chờ truyền bộ lọc (status, page) sang màn duyệt, nút Back và lần quay về sau khi Approve/Return/Reject giữ đúng bộ lọc đang chọn. Làm tương tự cho Quotation Approval Queue của Finance: nút Back ở màn Review Quotations và lần quay về sau khi Return/Reject giữ đúng bộ lọc.
- **Đánh giá:** Tôi yêu cầu đặt ô nhập tên cạnh Other để dòng mặt hàng gọn hơn. Với hàng chờ của Approver và Finance, tôi muốn giữ bộ lọc đang chọn khi quay lại từ trang chi tiết.
- **Kiểm chứng:** Tôi chọn Other ở ô Item và thấy ô nhập tên nằm cùng hàng. Trong hàng chờ của cả Approver và Finance Officer, tôi đổi bộ lọc, mở chi tiết một đề xuất rồi bấm Back. Cả hai màn đều giữ đúng bộ lọc tôi đã chọn.
- **Commit/PR:** `9c5f00f` (dòng Other), `388fc66` (giữ bộ lọc)

### P-24 — 15/12/2026 — Đổi danh mục không làm mất mặt hàng
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Sửa giúp t lỗi mất mặt hàng khi đổi Category của đề xuất. Lưu danh mục và các mặt hàng trong cùng một giao dịch ở backend. Nếu bất kỳ bước nào lỗi, giữ nguyên danh mục và toàn bộ mặt hàng đã lưu trước đó để người dùng có thể thử lại. Kiểm tra bằng một ca lưu thất bại giữa chừng. Lượt này chỉ sửa luồng đổi danh mục nhé.
- **Ngữ cảnh đưa cho AI:** Form đề xuất có danh mục (P-22) lưu từng bước: xóa dòng cũ, đổi danh mục, rồi thêm dòng mới.
- **Tóm tắt đầu ra:** AI thêm API `PUT /api/requests/{id}/category` kiểm tra mọi dòng trước rồi lưu danh mục và toàn bộ mặt hàng mới trong một giao dịch; form dùng API này khi đổi Category, các thao tác lưu khác giữ nguyên. Test mới giả lập lỗi khi đang ghi dòng hàng (sau khi dòng cũ đã xóa trong giao dịch), dòng không hợp lệ và phiên bản cũ: cả ba trường hợp danh mục, mặt hàng, phiên bản và lịch sử giữ nguyên, thử lại thì thành công.
- **Đánh giá:** Tôi yêu cầu lưu danh mục và mặt hàng cùng một lần để khi đổi danh mục mà gặp lỗi, Requester vẫn mở lại được bản nháp với dữ liệu cũ. Phạm vi bản sửa là danh mục và mặt hàng. Lý do mua vẫn được lưu riêng nếu sửa cùng lượt.
- **Kiểm chứng:** Tôi nhờ Codex rà mã và chạy lại bộ test. Cả 34 test backend đều qua và frontend build thành công. Ca kiểm tra giả lập lỗi giữa lúc ghi xác nhận danh mục, mặt hàng, phiên bản và lịch sử vẫn giữ nguyên. Thử lưu lại cùng dữ liệu thì thành công.
- **Commit/PR:** `8a6a3c1`

### P-25 — 15/12/2026 — Màn hình Suppliers theo danh mục
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > làm cho tôi màn hình supplliers gồm các nhà cung cấp theo danh mục, trước tiên chỉ để xem. Làm cho tôi mỗi danh mục tầm 5 nhà cung cấp
- **Ngữ cảnh đưa cho AI:** Ảnh chụp màn Suppliers của Procurement Officer đang là trang chờ ("This screen has not been built yet."); dữ liệu mẫu từ P-22 có 3–5 nhà cung cấp mỗi danh mục.
- **Tóm tắt đầu ra:** AI làm màn Suppliers chỉ xem: mỗi danh mục một bảng (Code, Name, Contact email) theo thứ tự danh mục, có bộ lọc danh mục và ô tìm theo tên, mã hoặc email (lưu trên URL). AI thêm 12 nhà cung cấp mẫu (tên giả, email đuôi `.example`) qua migration `MoreSampleSuppliers` để mỗi danh mục có đúng 5 nhà, và sửa test cho khớp.
- **Đánh giá:** Tôi chọn cách nhóm nhà cung cấp theo danh mục để PO dễ tra cứu trước khi nhập báo giá. Lượt này ưu tiên chức năng xem và tìm kiếm.
- **Kiểm chứng:** Tôi nhờ Claude triển khai danh sách theo danh mục. Git ghi nhận màn Suppliers và dữ liệu mẫu trong PR #37. Tôi tự thử bộ lọc danh mục trên trang Suppliers và thấy danh sách hiển thị đúng nhà cung cấp của danh mục đã chọn.
- **Commit/PR:** `d86131c`

### P-26 — 15/12/2026 — Màn Receiving & Reconciliation của Finance (nhận hàng)
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t màn Receiving & Reconciliation cho Finance Officer. Khi mở một đơn hàng, cho FO xem số lượng đã đặt, đã nhận và còn thiếu của từng mặt hàng, ghi nhận số lượng giao đợt này qua API, rồi xem lại lịch sử các đợt giao. Lượt này chỉ làm phần nhận hàng nhé.
- **Ngữ cảnh đưa cho AI:** Mục menu Receiving & Reconciliation của Finance đang là trang chờ; backend đã có `GET /api/requests/{id}/order` (số đã nhận, còn thiếu, các đợt giao) và `POST /api/requests/{id}/order/receipts`.
- **Tóm tắt đầu ra:** AI làm danh sách đơn hàng (lọc theo trạng thái, mặc định đơn còn chờ giao; cột đã nhận trên tổng, đợt giao gần nhất) và màn nhận hàng của một đơn: bảng Ordered/Received/Missing, ô nhập số lượng đợt này (kiểm tra số nguyên, không vượt số còn thiếu), nút điền đủ số còn thiếu, hộp xác nhận trước khi ghi, và lịch sử các đợt giao (mới nhất trước). Đơn bị cập nhật song song thì báo lỗi, tải lại số liệu và giữ ô đã nhập. Không đổi backend; chưa làm ký bàn giao, chuyển chứng từ, đóng đơn.
- **Đánh giá:** Tôi muốn Finance nhìn được số đã đặt, đã nhận và còn thiếu trên cùng một màn. Lịch sử theo từng đợt giúp đối chiếu số lượng đã nhận.
- **Kiểm chứng:** Tôi mở chi tiết đơn trên trình duyệt và thấy đơn đã nhận đủ 4/4 qua hai đợt, cả hai dòng hàng đều có Missing = 0.
- **Commit/PR:** `c3d4944` — PR #39

### P-27 — 15/12/2026 — Confirm Handover trên màn nhận hàng
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t phần Confirm Handover cho Finance Officer trên trang chi tiết nhận hàng. Chỉ cho xác nhận bàn giao khi đã nhận đủ tất cả mặt hàng. Khi bấm, mở hộp thoại xác nhận rồi lưu qua API. Sau khi lưu thành công, hiển thị người xác nhận và thời điểm bàn giao. Lượt này chỉ làm phần bàn giao nhé.
- **Ngữ cảnh đưa cho AI:** Màn nhận hàng từ P-26; backend đã có `POST /api/requests/{id}/order/handover` (chỉ khi `Received`, mỗi đơn một lần, ghi chú không bắt buộc, tối đa 1000 ký tự).
- **Tóm tắt đầu ra:** AI thêm khung Handover trên trang nhận hàng: nút Confirm Handover chỉ bấm được khi đã nhận đủ (chưa đủ thì nút mờ và ghi còn thiếu bao nhiêu), hộp xác nhận có ô ghi chú không bắt buộc, sau khi lưu hiện người xác nhận, thời điểm và ghi chú. Nếu người khác đã xác nhận trước thì báo lỗi và tải lại, không ghi đè. Không đổi backend; chưa làm chuyển chứng từ và đóng đơn.
- **Đánh giá:** Tôi yêu cầu chỉ xác nhận bàn giao sau khi đã nhận đủ hàng và lưu người xác nhận cùng thời điểm để tra cứu.
- **Kiểm chứng:** Tôi tự xác nhận bàn giao trên trang chi tiết đơn. Sau khi tải lại trang, tôi vẫn thấy thông tin bàn giao đã lưu.
- **Commit/PR:** `c3d4944` — PR #39

### P-28 — 15/12/2026 — Khung trang Dashboard của Finance
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t trang Dashboard trong menu Finance Officer. Lượt này chỉ dựng bố cục cho bộ lọc thời gian, các thẻ KPI, bảng tổng hợp và khu vực cho hai biểu đồ. Kiểm tra xem API dashboard đã có chưa và báo t API trả được những dữ liệu nào. Chưa cần làm chi tiết biểu đồ hay deploy nhé.
- **Ngữ cảnh đưa cho AI:** Mục menu Dashboard của Finance đang là trang chờ; issue #10 (FE-04) và #15 (DB-04 — API tổng hợp của Kiên).
- **Tóm tắt đầu ra:** AI kiểm tra backend trên `main`, các nhánh trên GitHub và tài liệu: chưa có API dashboard/tổng hợp nào, việc này thuộc DB-04 (issue #15, hạn 16–17/12). AI dựng bố cục: bộ lọc thời gian (This month, Last 30 days, This quarter, This year, Custom range; lưu trên URL, báo lỗi khi ngày bắt đầu sau ngày kết thúc), 4 thẻ KPI, hai khung biểu đồ và bảng tổng hợp theo danh mục. Mọi số liệu hiện "—" kèm thông báo chưa có API, không dùng số giả.
- **Đánh giá:** Tôi chọn giữ bố cục khi mở rộng vì bốn KPI nằm cùng hàng, hai biểu đồ dễ xem cạnh nhau và bảng theo danh mục đọc rõ.
- **Kiểm chứng:** Tôi mở Dashboard ở kích thước rộng và xem lại bốn thẻ KPI, hai khung biểu đồ và bảng tổng hợp. Ở lượt dựng khung, dữ liệu tổng hợp vẫn đang chờ API.
- **Commit/PR:** `c3d4944` — PR #39

### P-29 — 15/12/2026 — Chuẩn bị cấu hình deploy Cloudflare Pages
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Tạm để Dashboard chờ API của Kiên. Giờ kiểm tra giúp t cấu hình deploy frontend lên Cloudflare Pages. Chỉ t cần điền gì ở phần build, URL API Railway và kiểm tra mở trực tiếp các đường dẫn như /finance/receipts. Lượt này chuẩn bị cấu hình thôi, chưa publish nhé.
- **Ngữ cảnh đưa cho AI:** `frontend/` (Vite, `VITE_API_BASE_URL` trong `src/api/client.ts`, `.env.example`), CORS trong `backend/PurchaseRequests.Api/Program.cs`, `docs/railway-deploy-checklist.md`.
- **Tóm tắt đầu ra:** AI kiểm tra: frontend đã đọc URL API từ `VITE_API_BASE_URL` (ghép vào lúc build), backend chỉ nhận đúng origin khai báo trong `Cors__AllowedOrigins__*` (thử preflight từ một origin `.pages.dev` thì không có header cho phép). AI thêm `frontend/.node-version` (Node 22), viết `docs/cloudflare-pages-deploy.md` (build settings, biến môi trường, CORS, deep link, các bước kiểm tra và lỗi thường gặp), cập nhật README frontend. Kiểm tra bản build với URL Railway mẫu: URL có trong bundle; mở trực tiếp `/finance/receipts`, trang nhận hàng của một đơn, `/procurement/suppliers` đều trả app, đường dẫn lạ hiện trang 404 của app. Chưa publish.
- **Đánh giá:** Tôi chuẩn bị cấu hình deploy trước để có thể nối Railway khi API sẵn sàng.
- **Kiểm chứng:** Claude báo đã thử build với URL Railway mẫu và thử mở trực tiếp các đường dẫn trên bản chạy local. Kết nối thật trên Pages được kiểm chứng ở P-34.
- **Commit/PR:** `7aac571` — PR #39

### P-30 — 15/12/2026 — Màn User Accounts cho Administrator
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t trang Users trong menu Admin. Hiện tên đăng nhập, tên hiển thị, vai trò và trạng thái tài khoản. Cho Admin tạo tài khoản, sửa thông tin, đổi vai trò và khóa hoặc mở khóa tài khoản. Dùng API hiện có. Nếu thiếu API cho thao tác nào thì báo t. Giữ giao diện tiếng Anh như các màn trước. Lượt này chỉ làm trang Users nhé.
- **Ngữ cảnh đưa cho AI:** API quản lý tài khoản `/api/admin/users` vừa merge (PR #40): xem danh sách, tạo, sửa tên hiển thị/vai trò/mật khẩu, xóa mềm; chưa có trạng thái khóa.
- **Tóm tắt đầu ra:** AI làm màn User Accounts (`/admin/users`): bảng tên đăng nhập, tên hiển thị, vai trò, trạng thái, lần sửa gần nhất; tìm kiếm và lọc vai trò giữ trên URL; hộp thoại tạo tài khoản (tên đăng nhập tự chuyển chữ thường, mật khẩu nhập hai lần) và sửa tài khoản (tên hiển thị, vai trò, đặt lại mật khẩu nếu cần). Chặn trước việc hạ vai trò của Administrator cuối cùng; sửa tài khoản của chính mình thì đăng xuất để đăng nhập lại; người khác sửa trước (409) thì tải lại và giữ nội dung đã nhập. AI báo API chưa có khóa/mở khóa nên màn hình chỉ hiện thông báo, mọi tài khoản trong danh sách là Active.
- **Đánh giá:** Các thao tác tạo tài khoản, sửa thông tin và đổi vai trò hoạt động đúng khi tôi thử. Tôi phát hiện trang chưa có nút xóa tài khoản dù backend đã có API xóa mềm. Khóa và mở khóa vẫn chưa được hỗ trợ.
- **Kiểm chứng:** Tôi tự tạo tài khoản thử, tải lại trang rồi kiểm tra tìm kiếm và lọc vai trò. Tôi đổi tên hiển thị và vai trò sang Approver, để trống mật khẩu mới, rồi đăng nhập bằng mật khẩu cũ. Tài khoản hiện tên mới, vào đúng khu vực Approver và không truy cập được trang Users của Admin. Tôi cũng thử dữ liệu sai và kiểm tra thao tác đổi vai trò của Administrator cuối cùng. Các trường hợp này đều cho kết quả như mong đợi.
- **Commit/PR:** nhánh `feat/admin-users-page`

### P-31 — 15/12/2026 — Nút Delete trên màn User Accounts
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Thêm nút Delete vào trang User Accounts giúp t. Hỏi xác nhận trước khi gọi API xóa mềm. Xóa thành công thì cập nhật danh sách. Không cho xóa tài khoản đang đăng nhập hoặc Administrator cuối cùng.
- **Ngữ cảnh đưa cho AI:** Màn User Accounts ở P-30; API `DELETE /api/admin/users/{username}?version=` xóa mềm (không khôi phục, không dùng lại tên đăng nhập).
- **Tóm tắt đầu ra:** AI thêm nút Delete mỗi dòng, mở hộp xác nhận nêu rõ tài khoản sẽ không đăng nhập được, không khôi phục được và tên đăng nhập không dùng lại được. Nút bị khóa với tài khoản đang đăng nhập và Administrator cuối cùng; rê chuột vào nút hiện lý do (lúc đầu AI dùng `title`, nhưng nút bị khóa không nhận sự kiện chuột nên không hiện, Trang báo lại thì AI đổi sang tooltip tự vẽ). Xóa xong thì bỏ dòng khỏi danh sách và báo thành công; người khác sửa trước (409) thì tải lại và giữ hộp thoại để kiểm tra lại. Thu gọn bảng để cột thao tác vừa màn 1280px.
- **Đánh giá:** Tôi yêu cầu thêm Delete để Admin có thể xóa tài khoản không còn dùng. Hộp xác nhận giải thích hậu quả trước khi xóa. Tôi góp ý hiển thị lý do khi nút bị khóa.
- **Kiểm chứng:** Tôi phát hiện nút bị khóa chưa hiện lý do khi rê chuột và báo Claude chỉnh lại. Tôi tự xóa một tài khoản thử. Sau khi xóa, tài khoản biến mất khỏi danh sách User Accounts và tôi không đăng nhập được bằng tài khoản đó nữa.
- **Commit/PR:** nhánh `feat/admin-users-page`

### P-32 — 15/12/2026 — Màn Monthly Budget cho Administrator
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Làm giúp t trang Monthly Budget trong menu Admin. Cho chọn tháng, năm và nhập mức ngân sách bằng VND để lưu qua API. Với tháng hiện tại, hiển thị số ngân sách API trả về. Nếu backend chưa cho đọc ngân sách của tháng khác, báo rõ trên form để người dùng biết. Lượt này chỉ làm màn Monthly Budget nhé.
- **Ngữ cảnh đưa cho AI:** API ngân sách tháng trên main (PR #41, #42): `PUT /api/config/budgets/{yyyyMM}` đặt ngân sách còn lại của một tháng, `GET /api/config/budgets/current` chỉ đọc tháng UTC hiện tại; Finance duyệt báo giá thì trừ vào số này.
- **Tóm tắt đầu ra:** AI thêm mục Monthly Budget vào menu Admin (`/admin/budget`): thẻ tháng hiện tại hiện ngân sách còn lại API trả về (hoặc báo chưa đặt); form chọn tháng, năm (2000–2100) và nhập số tiền VND tự thêm dấu phẩy, chỉ nhận số nguyên; hộp xác nhận trước khi lưu nêu rõ số mới thay hẳn số cũ. Chọn tháng khác tháng hiện tại thì form báo backend chưa đọc được ngân sách tháng đó nên không biết số đã lưu. Ghi chú tháng tính theo UTC (đến 07:00 ngày 1 giờ Việt Nam vẫn là tháng trước).
- **Đánh giá:** Tôi yêu cầu Admin chọn tháng, năm và đặt ngân sách bằng VND. Hộp xác nhận cần nói rõ số mới sẽ thay số cũ. Khi chọn tháng khác, form cần giải thích rằng hiện chỉ đọc được số dư tháng hiện tại.
- **Kiểm chứng:** Tôi tự lưu ngân sách tháng hiện tại trên trang Monthly Budget. Sau khi tải lại trang, số tiền hiển thị đúng với số tôi vừa lưu.
- **Commit/PR:** nhánh `feat/admin-users-page`

### P-33 — 15/12/2026 — Khóa và mở khóa tài khoản trên màn User Accounts
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Nam Anh thêm xong r
- **Ngữ cảnh đưa cho AI:** Trả lời phần AI báo thiếu API khóa/mở khóa ở P-30. Nam Anh đã merge PR #43: trường `isLocked`, `PUT /api/admin/users/{username}/lock` và `/unlock` kèm `version`; không khóa được chính mình hoặc Administrator cuối cùng chưa bị khóa.
- **Tóm tắt đầu ra:** AI bỏ thông báo "chưa khóa được", thêm nhãn Active/Locked, bộ lọc trạng thái, nút Lock/Unlock mỗi dòng với hộp xác nhận (khóa thì đăng xuất ngay, mở khóa thì đăng nhập lại bằng mật khẩu cũ). Nút bị khóa có tooltip lý do; luật "Administrator cuối cùng" cho sửa vai trò, xóa và khóa tính trên Administrator chưa bị khóa, giống backend. Khi người khác đã khóa/mở khóa trước (409), AI ban đầu đổi hộp thoại thành thao tác ngược lại; AI tự phát hiện khi chạy thử và sửa thành đóng hộp thoại, báo đã có người làm. Cột Last updated chỉ hiện ngày để bảng vừa màn 1280px.
- **Đánh giá:** Tôi giữ chức năng Lock và Unlock vì Admin có thể tạm ngừng quyền đăng nhập của một tài khoản rồi mở lại khi cần. Người dùng tiếp tục dùng được mật khẩu cũ sau khi mở khóa.
- **Kiểm chứng:** Tôi tự khóa một tài khoản thử trong User Accounts. Khi tài khoản bị khóa, tôi nhập đúng mật khẩu nhưng hệ thống vẫn chặn đăng nhập. Sau khi mở khóa, tôi dùng lại cùng mật khẩu và đăng nhập thành công.
- **Commit/PR:** nhánh `feat/admin-users-page`

### P-34 — 15/12/2026 — Nối dữ liệu thật vào Dashboard của Finance Officer
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Kiên đã sửa api rồi, kiểm tra và kết nối lại

  > kiên sửa rồi đó
- **Ngữ cảnh đưa cho AI:** Khung Dashboard ở P-28. Trước đó Trang đã nhờ AI kiểm tra API của Kiên ba lần (nhánh `feat/issue-14-db-03`, `feat/issue-15-db-04`); các lần đó API chưa map hoặc làm hỏng API đang dùng. Commit mới `8a74f32` của Kiên map `GET /api/dashboard/fo/summary`, bật lại API đơn hàng và giới hạn quyền Finance.
- **Tóm tắt đầu ra:** AI nối Dashboard với `/api/dashboard/fo/summary` theo khoảng ngày của bộ lọc: 4 thẻ KPI (số đề xuất kèm số chưa có báo giá, giá trị đặt hàng gồm thuế và phí, đơn còn chờ giao kèm số hàng thiếu, đơn đã nhận đủ), biểu đồ cột giá trị đặt hàng theo ngày (gộp theo tháng khi khoảng dài hơn 62 ngày), biểu đồ thanh số đề xuất theo trạng thái, bảng theo danh mục với dòng tổng khớp KPI. Khoảng ngày sai không gọi API; đổi khoảng liên tục thì hủy phản hồi cũ. AI báo backend của Kiên giờ bắt buộc có PostgreSQL nên không chạy được trên máy (33/38 test lỗi) và Dashboard đọc database riêng, không phải dữ liệu app đang ghi; AI kiểm tra giao diện bằng server giả trả JSON đúng cấu trúc mẫu. Lần kiểm tra sau (commit `50bdd20`): Dashboard của Kiên đã đọc `RequestDbContext`, nhánh đã gồm `main`, 42/42 test qua; AI chạy backend của Kiên với SQLite, tạo đề xuất, báo giá, đơn và phiếu nhận qua API của app, lùi một đơn sang tháng 11, rồi đối chiếu Dashboard với các khoảng This month, Last 30 days, tháng 11, tháng 10 (trống) và This year.
- **Đánh giá:** Tôi giữ bố cục đã duyệt và dùng API tổng hợp của Kiên để các chỉ số, biểu đồ và bảng cùng lấy dữ liệu theo khoảng ngày.
- **Kiểm chứng:** Tôi đăng nhập bằng Finance Officer trên Cloudflare Pages, mở Dashboard và chụp tab Network. Ảnh cho thấy GET /api/dashboard/fo/summary gọi domain Railway và trả 200 OK cho khoảng 01–15/12/2026. Claude báo đã thử nhiều khoảng ngày trên local. Tôi cũng tự đổi khoảng ngày trên bản Pages và thấy số liệu Dashboard cập nhật đúng theo khoảng đã chọn.
- **Commit/PR:** PR #39 (nhánh `feat/issue-10-receiving-dashboard`)

### P-35 — 15/12/2026 — Bỏ màn trống Budget Confirmation và Dashboard của Approver
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Bỏ hai màn đang trống giúp t: Budget Confirmation của Finance Officer và Dashboard của Approver. Cho Finance vào Quotation Approval Queue mặc định và chuyển link cũ /finance/budget về đó. Chuyển link cũ /approver/dashboard về Need Approval Queue. Giữ nguyên Dashboard của Finance, phần kiểm tra ngân sách khi duyệt báo giá và Monthly Budget của Admin nhé.
- **Ngữ cảnh đưa cho AI:** Menu theo vai trò trong `frontend/src/auth/roles.ts` và bảng route trong `frontend/src/App.tsx`; hai mục Budget Confirmation và Dashboard của Approver chỉ mở trang chờ "This screen has not been built yet".
- **Tóm tắt đầu ra:** AI bỏ hai mục khỏi menu. Sau đăng nhập, mỗi vai trò vào mục menu đầu tiên, nên Finance vào Quotation Approval Queue. AI thêm `LEGACY_REDIRECTS` trong `App.tsx`: `/finance/budget` chuyển về `/finance/quote-queue`, `/approver/dashboard` chuyển về `/approver/need-queue`; hai đường dẫn này vẫn nằm trong khu vực của vai trò nên người khác vai trò bị chuyển tới trang 403. Dashboard của Finance, kiểm tra ngân sách khi duyệt báo giá và Monthly Budget của Admin không đổi.
- **Đánh giá:** Tôi yêu cầu bỏ hai màn giữ chỗ để Finance vào hàng chờ duyệt báo giá và Approver vào hàng chờ duyệt nhu cầu.
- **Kiểm chứng:** Codex đối chiếu commit đã merge. Ảnh Network ở P-34 cũng cho thấy menu Finance bắt đầu bằng Quotation Approval Queue. Tôi tự mở hai đường dẫn cũ trên bản công khai. /finance/budget chuyển về Quotation Approval Queue và /approver/dashboard chuyển về Need Approval Queue.
- **Commit/PR:** cb83ad4 — PR #45

### P-36 — 15/12/2026 — Gộp dòng trùng mặt hàng trong đề xuất
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > Sửa form tạo và sửa đề xuất của Requester giúp t. Khi thêm lại cùng một mặt hàng, tự gộp thành một dòng và cộng số lượng. Ví dụ, Ink cartridge × 5 rồi thêm Ink cartridge × 3 thì còn một dòng Ink cartridge × 8. Với item có sẵn, so theo mã mặt hàng. Với item Other, chỉ gộp các dòng Other có cùng tên sau khi bỏ khoảng trắng thừa và bỏ qua hoa/thường.
  >
  > Lưu kết quả đã gộp ở backend để khi đề xuất sang màn báo giá, Procurement Officer chỉ cần nhập một đơn giá cho 8 món. Thử lưu nháp, mở lại, rồi gửi và duyệt đề xuất để kiểm tra màn báo giá hiện đúng một dòng. Với đề xuất cũ đã duyệt hoặc đã có báo giá, báo t cách xử lý trước khi sửa dữ liệu đã lưu nhé
- **Ngữ cảnh đưa cho AI:** Form `RequestForm.tsx` (dùng cho tạo và sửa) lưu bằng cách so với bản đã lưu rồi gọi thêm/sửa/xóa từng dòng; API dòng hàng trong `RequestEndpoints.cs`; dòng hàng có `CatalogItemId` (null là hàng Other).
- **Tóm tắt đầu ra:** Backend gộp dòng cùng mặt hàng khi thêm, sửa dòng và khi thay toàn bộ dòng (giữ dòng đã có, cộng số lượng; tổng vượt giới hạn `int` trả `400`); tên Other được bỏ khoảng trắng thừa; thay dòng mà không đổi danh mục ghi lịch sử `LinesReplaced`. Form báo dưới dòng trùng "Same item as line N…", gộp trước khi lưu, kiểm tra tổng số lượng; khi đổi chéo hai dòng thì lưu toàn bộ dòng một lần để backend không gộp giữa chừng. Thêm 6 test backend (48/48 qua). Thử trên trình duyệt: lưu nháp Ink × 5 + Ink × 3 và hai dòng Other khác hoa/thường, mở lại còn 2 dòng (Ink × 8); thêm Ink × 2 khi sửa thành Ink × 10; đổi chéo hai dòng; gửi, duyệt, màn báo giá hiện một dòng mỗi mặt hàng. Dữ liệu cũ chưa sửa, chờ Trang quyết định.
- **Đánh giá:** Tôi yêu cầu cộng số lượng các dòng trùng để Procurement Officer chỉ cần nhập một đơn giá cho mỗi mặt hàng.
- **Kiểm chứng:** Codex chạy build frontend và 6/6 test gộp dòng backend thành công, gồm cả ca dữ liệu sau khi duyệt sang màn báo giá. Tôi đã thử trên bản công khai và báo lại khi còn thấy dòng trùng. Lượt chỉnh phản hồi ngay trên form được ghi ở P-38.
- **Commit/PR:** `428b6e0` — PR #48

### P-37 — 15/12/2026 — Tô xanh báo giá rẻ nhất và giao nhanh nhất
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > tôi muốn sửa thêm, phần tag Lowest total và Fastest delivery cho thành màu xanh lá. Và bên nào nhanh hơn (ví dụ như nova) thì ở lead time của nova sẽ màu xanh. Còn bên nào total ít hơn thì số tiền đó cũng là màu xanh
- **Ngữ cảnh đưa cho AI:** Ảnh chụp bảng Quotations trên màn so sánh báo giá của Procurement; bảng dùng chung `components/QuotationTable.tsx` (cũng có trên màn duyệt báo giá của Finance).
- **Tóm tắt đầu ra:** AI đổi nhãn Lowest total và Fastest delivery sang nền xanh lá (`badge-best`), tô xanh lá và đậm ô Lead time của báo giá giao nhanh nhất và ô Total của báo giá rẻ nhất (`best-value`). Chỉ tô khi có từ 2 báo giá, giống cách gắn nhãn. Kiểm tra trên màn Compare Quotations với 2 báo giá thử.
- **Đánh giá:** Tôi muốn làm nổi bật trực tiếp tổng thấp nhất và thời gian giao nhanh nhất để PO dễ đọc bảng so sánh.
- **Kiểm chứng:** Claude báo đã thử bảng so sánh với hai báo giá. Tôi tự xem bảng so sánh trên bản deploy và xác nhận màu xanh làm nổi bật đúng thời gian giao nhanh nhất và tổng tiền thấp nhất.
- **Commit/PR:** `5c155f4` — PR #48

### P-38 — 15/12/2026 — Gộp dòng trùng ngay khi rời khỏi dòng
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > sao tôi chạy trên trình duyệt thật vẫn chưa gộp các item trùng nhau vào
  >
  > tôi ấn Save rồi xem lại request vẫn chưa gộp
- **Ngữ cảnh đưa cho AI:** Bản công khai sau PR #48; form `RequestForm.tsx` chỉ gộp dòng trùng lúc bấm lưu.
- **Tóm tắt đầu ra:** AI kiểm tra bản công khai đã có code mới và database local không có dòng trùng, nghi tab mở từ trước khi deploy vẫn chạy code cũ. AI thêm gộp ngay trên form: nhập xong số lượng của dòng trùng và rời khỏi dòng thì dòng đó được cộng vào dòng đầu, kèm thông báo "Combined … into line N: quantity is now …". Thử trên trình duyệt: Ink × 5 + Ink × 3 thành Ink × 8 ngay khi rời dòng.
- **Đánh giá:** Tôi muốn thấy số lượng đã gộp ngay trên form để kiểm tra trước khi bấm Save.
- **Kiểm chứng:** Claude báo đã nhập Ink cartridge × 5 và × 3, rồi thấy một dòng × 8 khi rời dòng. Tôi tự thử lại trên bản deploy và thấy các dòng trùng được gộp đúng, số lượng được cộng lại.
- **Commit/PR:** c1e23c9 — PR #49

### P-39 — 15/12/2026 — Nhãn Approved cùng màu xanh ở màn Approver
- **Công cụ:** Claude Code (Claude Opus 5.5)
- **Prompt (nguyên văn):**
  > tại sao cùng là approved mà cái có màu xanh, cái màu xám
- **Ngữ cảnh đưa cho AI:** Ảnh chụp Need Approval Queue trên bản công khai; `StatusBadge.tsx`, `approverStatus.ts`.
- **Tóm tắt đầu ra:** AI giải thích màn Approver gọi chung "Approved" cho mọi trạng thái sau duyệt nhu cầu nhưng màu lấy theo trạng thái thật (chỉ NeedApproved, QuoteApproved có màu xanh). AI thêm `styleAs` cho `StatusBadge` để mọi nhãn "Approved" ở màn Approver dùng màu xanh. Thử trên trình duyệt với một đề xuất vừa duyệt và một đề xuất đã gửi báo giá cho Finance: cả hai đều xanh.
- **Đánh giá:** Tôi muốn các đề xuất cùng hiện Approved trong khu vực Approver có màu nhất quán để dễ đọc hàng chờ.
- **Kiểm chứng:** Claude báo đã thử một đề xuất vừa duyệt và một đề xuất đã gửi báo giá cho Finance. Cả hai nhãn Approved đều hiện màu xanh. Tôi tự kiểm tra hàng chờ của Approver trên bản deploy và thấy các nhãn Approved đều có màu xanh.
- **Commit/PR:** 34c9260 — PR #49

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
| 7 | P-12 | Trang của PO có tiêu đề "Quotations", bộ lọc "Need quotations" và thêm cột "Need approved" | Tên chưa rõ và bảng nhiều cột khó đọc | Yêu cầu AI đổi tiêu đề thành "Approved Requests", bộ lọc thành "Quotation progress" và bỏ cột "Need approved"; kiểm tra lại trên trình duyệt | `c0beaa3` |
| 8 | P-12 | Bộ lọc của trang PO lọc theo trạng thái đề xuất và mỗi dòng ghi "2 of 2–3" | PO cần lọc theo tiến độ nhập báo giá; "2 of 2–3" khó đọc | Yêu cầu AI đổi bộ lọc thành "Quotation progress" với All, Not started, In progress, Ready to compare và ghi "1 quotation"/"2 quotations"; kiểm tra từng lựa chọn trên trình duyệt | `c0beaa3` |
| 9 | P-13 | Trang nhập báo giá xếp dọc: lý do, mặt hàng, bảng báo giá, form mở khi bấm nút | PO phải cuộn lên xuống để đối chiếu đề xuất khi nhập giá | Gửi mockup hai cột và yêu cầu AI làm theo: đề xuất và báo giá đã lưu bên trái, form luôn mở bên phải; kiểm tra lưu, Cancel và màn hình hẹp trên trình duyệt | `c0beaa3` |
| 10 | P-17 | Màn Create Purchase Order chỉ mở từ khung "Quotation approved"; trang báo giá đã duyệt vẫn hiện form thêm báo giá và nút Compare quotations; trước khi tạo đơn chưa có đơn giá từng dòng | Báo giá đã duyệt không cần nhập hay so sánh nữa; menu Purchase Orders chưa tạo được đơn | Yêu cầu AI ẩn form và nút so sánh, để Create Purchase Order làm nút chính, thêm New Purchase Order ở menu Purchase Orders dùng chung form; tự điền đơn giá; kiểm tra cả hai luồng, danh sách sau khi tải lại và đề xuất đã có đơn không còn trong danh sách chọn | `18875c5` |
| 11 | P-19 | Form tạo đơn mở từ New Purchase Order có thêm link "Choose another request", còn Back về danh sách đơn | Thừa một link; muốn chọn đề xuất khác thì chỉ cần Back về danh sách chọn | Yêu cầu AI bỏ link, đổi Back thành "Back to Approved Requests" về danh sách đề xuất đã duyệt giá, chưa có đơn; Cancel vẫn về danh sách đơn; kiểm tra trên trình duyệt | `18875c5` |
| 12 | P-19 | Để bỏ khung thứ hai quanh bảng Items, AI chỉ bỏ viền bo; bảng vẫn có lề và nền đầu bảng riêng nên vẫn trông như hai khung | Hiểu sai ý: Trang muốn bảng nằm thẳng trong thẻ Items | Gửi lại ảnh, yêu cầu chỉ để bảng trong thẻ; AI cho bảng sát mép thẻ ngay dưới tiêu đề, bỏ nền đầu bảng; kiểm tra lại trên trình duyệt | `18875c5` |
| 13 | P-21 | Sau khi Finance bấm Return, màn hình quay về Quotation Approval Queue; hàng chờ không có bộ lọc cho đề xuất đã trả lại và backend không cho Finance xem lại đề xuất đó | Finance cần theo dõi các báo giá mình đã trả về cho tới khi PO gửi lại | Yêu cầu AI cho danh sách hiện cả báo giá bị trả về; AI hỏi trước rồi sửa backend cho Finance xem (chỉ đọc), thêm bộ lọc và nhãn "Returned to procurement", sửa test và tài liệu API; kiểm tra lại trên trình duyệt | `e150c11` |
| 14 | P-22 | Gợi ý ban đầu: Other chỉ là một danh mục; một nhà cung cấp thuộc nhiều danh mục (Acme Office Supplies ở cả Stationery và Printing Supplies); mỗi danh mục đúng 3 nhà cung cấp, danh mục Other không có | Chưa đúng nghiệp vụ Trang muốn: hàng không có trong danh mục cũng phải nhập được; nhà cung cấp phải gắn rõ với một danh mục | Yêu cầu AI: Other có ở cả ô Item (đề xuất vẫn giữ danh mục) và ô Category; mỗi nhà cung cấp thuộc đúng một danh mục, 3–5 nhà cung cấp cho mỗi danh mục kể cả Other; form báo giá của PO chỉ hiện nhà cung cấp cùng danh mục; kiểm tra các trường hợp trên trình duyệt | `9c5f00f` |
| 15 | P-23 | Chọn Other ở ô Item thì ô nhập tên hiện thành một dòng riêng bên dưới ô chọn | Tốn chỗ, mỗi mặt hàng Other chiếm hai dòng | Yêu cầu AI để một dòng gồm "Other:" và ô nhập tên; kiểm tra lại trên trình duyệt | `9c5f00f` |
| 16 | P-23 | Nút Back ở màn duyệt của Approver (và màn Review Quotations của Finance) luôn về hàng chờ mặc định "Waiting for approval" | Đang lọc trạng thái khác (ví dụ All statuses) thì quay lại bị mất bộ lọc | Yêu cầu AI giữ nguyên bộ lọc khi quay lại, làm cho cả Approver và Finance; kiểm tra màn Approver trên trình duyệt | `388fc66` |
| 17 | P-22, P-24 | Form lưu đổi danh mục thành nhiều lệnh riêng: xóa dòng cũ, đổi danh mục, rồi thêm dòng mới | Nếu lỗi giữa chừng, đề xuất mất mặt hàng cũ hoặc bị đổi danh mục mà chưa có mặt hàng mới | Yêu cầu AI lưu danh mục và mặt hàng trong cùng một giao dịch ở backend, lỗi thì giữ nguyên dữ liệu cũ để thử lại; AI thêm API đổi danh mục một lần và test giả lập lỗi giữa chừng | `8a6a3c1` |
| 18 | P-22, P-25 | Dữ liệu mẫu chỉ có 3–5 nhà cung cấp mỗi danh mục (có danh mục chỉ 3 nhà) | Ít lựa chọn khi so sánh báo giá và khi xem màn Suppliers | Yêu cầu AI bổ sung để mỗi danh mục có khoảng 5 nhà cung cấp; AI thêm 12 nhà cung cấp mẫu qua migration mới, mỗi danh mục đúng 5 nhà | `d86131c` |
| 19 | P-26 | Ô lọc trạng thái của danh sách nhận hàng có 6 lựa chọn chồng nhau: Awaiting delivery đã gồm Nothing received yet, còn Closed luôn trống vì chưa có bước đóng đơn | Người dùng khó phân biệt các lựa chọn, dễ tưởng là lỗi | Trang hỏi Closed khác Fully received thế nào và vì sao Awaiting giống Nothing received yet, rồi đồng ý rút gọn; AI giữ 4 lựa chọn: Awaiting delivery, Partially received, Fully received, All orders | `c3d4944` |
| 20 | P-30, P-31 | Màn User Accounts không có nút xóa: AI cố ý bỏ vì xóa là vĩnh viễn và Trang chưa yêu cầu | Admin cần xóa được tài khoản không còn dùng | Yêu cầu AI thêm nút Delete có hộp xác nhận, gọi API xóa mềm, cập nhật danh sách; không cho xóa tài khoản đang đăng nhập hoặc Administrator cuối cùng; kiểm tra trên trình duyệt | `a6f67cf` (PR #44) |
| 21 | P-30 | Menu Admin vẫn còn mục Settings chỉ mở trang trống | Không có chức năng nào cho Settings, để lại gây hiểu nhầm | Yêu cầu AI bỏ mục Settings, giữ User Accounts và Monthly Budget; kiểm tra menu và đường dẫn cũ `/admin/settings` hiện trang 404 | `a6f67cf` |
| 22 | P-35 | Finance có mục Budget Confirmation và Approver có mục Dashboard nhưng cả hai chỉ mở trang trống | Kiểm tra ngân sách đã nằm trong bước duyệt báo giá và Admin có Monthly Budget, nên hai màn này không còn việc gì; để lại gây hiểu nhầm | Yêu cầu AI bỏ hai mục, cho Finance vào Quotation Approval Queue mặc định, chuyển link cũ về màn thay thế; kiểm tra menu, trang sau đăng nhập và hai link cũ | `cb83ad4` |

## 4. Dòng thời gian

| Ngày | Việc đã làm | Phần có AI hỗ trợ (mã prompt) |
| --- | --- | --- |
| 10/12 | Tổng hợp nhiệm vụ, lập khung minh chứng AI | P-01, P-02 |
| 11/12 | Tóm tắt project; dựng khung frontend, đăng nhập, điều hướng theo vai trò (issue #7); đổi giao diện sang tiếng Anh; thêm icon menu | P-03, P-04, P-05 |
| 12/12 | Các trang đề xuất của Requester; hàng chờ duyệt của Approver (issue #8) | P-06, P-07, P-08, P-09, P-10 |
| 13/12 | Hàng chờ duyệt báo giá của Approver (issue #8, sau đó bỏ theo quyết định của nhóm); danh sách đề xuất, nhập và so sánh báo giá của Procurement Officer; nối nút gửi báo giá cho Finance (P-14); màn duyệt và hàng chờ duyệt báo giá của Finance (P-15, P-16); màn Create Purchase Order và danh sách Purchase Orders (P-17, P-18) (issue #9) | P-11, P-12, P-13, P-14, P-15, P-16, P-17, P-18 |
| 14/12 | Back/Cancel của form tạo đơn quay về đúng nơi mở, bỏ khung thừa quanh bảng Items, gọn phần cuối form (issue #9) | P-19, P-20 |
| 14/12 | Nút Return và Reject báo giá cho Finance | P-21 |
| 14/12 | Danh mục sản phẩm cho đề xuất, nhà cung cấp theo danh mục cho PO | P-22 |
| 14/12 | Dòng Other một hàng; giữ bộ lọc hàng chờ Approver và Finance khi quay lại | P-23 |
| 15/12 | Đổi danh mục lưu cùng mặt hàng trong một giao dịch | P-24 |
| 15/12 | Màn hình Suppliers theo danh mục, 5 nhà cung cấp mẫu mỗi danh mục | P-25 |
| 15/12 | Màn Receiving & Reconciliation của Finance: nhận hàng theo đợt và lịch sử đợt giao | P-26 |
| 15/12 | Confirm Handover trên màn nhận hàng của Finance | P-27 |
| 15/12 | Khung trang Dashboard của Finance (chưa có API tổng hợp) | P-28 |
| 15/12 | Chuẩn bị cấu hình deploy Cloudflare Pages (chưa publish) | P-29 |
| 15/12 | Màn User Accounts cho Administrator (tạo, sửa, đổi vai trò, xóa) | P-30, P-31 |
| 15/12 | Màn Monthly Budget cho Administrator | P-32 |
| 15/12 | Khóa và mở khóa tài khoản trên màn User Accounts | P-33 |
| 15/12 | Dashboard Finance dùng dữ liệu từ API tổng hợp (DB-04) | P-34 |
| 15/12 | Bỏ màn trống Budget Confirmation (Finance) và Dashboard (Approver), chuyển link cũ | P-35 |
| 15/12 | Gộp dòng trùng mặt hàng trong đề xuất (form và backend) | P-36 |
| 15/12 | Tô xanh nhãn và số của báo giá rẻ nhất, giao nhanh nhất | P-37 |
| 15/12 | Gộp dòng trùng ngay khi rời khỏi dòng trên form | P-38 |
| 15/12 | Nhãn Approved cùng màu xanh ở màn Approver | P-39 |

## 5. Phần đóng góp: tự làm và AI hỗ trợ

| Hạng mục | Tự làm | AI hỗ trợ | Ghi chú |
| --- | --- | --- | --- |
| Đăng nhập, bố cục, điều hướng | Tự kiểm tra trên trình duyệt với 5 vai trò, đăng nhập sai, truy cập khác quyền và phiên đăng nhập | Khung mã ban đầu (P-04), đổi sang tiếng Anh, icon và màu giao diện (P-05) | |
| Danh sách / form / chi tiết đề xuất | Chọn 5 trạng thái cho bộ lọc và tự thử cả 5. Góp ý thêm Submit có xác nhận và rút bảng còn 3 cột. Tự thử sửa, gửi và xóa bản nháp, rồi sửa và gửi lại đề xuất bị trả về. Chốt quy tắc một danh mục mỗi đề xuất và tự thử cả hai cách dùng Other (P-22). Góp ý và kiểm tra ô nhập tên nằm cùng hàng với Other (P-23). | Danh sách, form và chi tiết đề xuất (P-06 đến P-09), danh mục sản phẩm (P-22), bố cục dòng Other (P-23) | |
| Hàng chờ duyệt, lịch sử | Tự thử luồng Requester gửi đề xuất và Approver duyệt, trả lại hoặc từ chối. Kiểm tra trạng thái, lý do và lịch sử xử lý bên Requester. Yêu cầu giữ bộ lọc khi quay lại từ chi tiết và tự thử nút Back ở cả hàng chờ Approver và Finance (P-23). | Hàng chờ và trang duyệt nhu cầu (P-10), lịch sử xử lý (P-08), giữ bộ lọc hai hàng chờ (P-23) | |
| Nhà cung cấp, báo giá, so sánh | Góp ý về bảng danh sách, bố cục form và việc tách nút Compare khỏi nút gửi. Tự thử gửi báo giá bằng tài khoản Procurement Officer, rồi mở hàng chờ và thử duyệt bằng tài khoản Finance Officer. Yêu cầu thêm Return và Reject cho Finance, tự thử cả hai thao tác và kiểm tra lý do hiển thị ở cả Finance và Procurement (P-21). Chốt mỗi nhà cung cấp thuộc một danh mục và tự kiểm tra bộ lọc nhà cung cấp theo đề xuất (P-22). | Danh sách đề xuất (P-12), nhập và so sánh báo giá (P-13), gửi cho Finance (P-14), màn duyệt và hàng chờ của Finance (P-15, P-16, P-21), danh mục và bộ lọc nhà cung cấp (P-22) | API gửi cho Finance đã được nối ở P-14. P-15 lúc đầu dùng dữ liệu mẫu. Admin đã có màn cấu hình ngân sách tháng (P-32). |
| PO, nhận hàng, bàn giao | Góp ý về hai lối tạo đơn, nút Back, bảng Items và hộp thoại xác nhận. Tự tạo đơn từ cả hai lối, tải lại để kiểm tra đơn vẫn hiện, thử Back và Cancel về đúng chỗ, và kiểm tra bấm Cancel trong hộp thoại chưa tạo đơn. | Form tạo đơn, danh sách và chi tiết đơn (P-17 đến P-20) | Minh chứng hiện có cho phần đơn đặt hàng. |
| Dashboard (KPI, bảng, biểu đồ, lọc) | Xem và chốt bố cục trên màn rộng. Tự đổi khoảng ngày trên Pages để kiểm tra số liệu cập nhật, rồi chụp Network xác nhận Dashboard gọi Railway và nhận 200 OK. | Dựng khung và nối API tổng hợp (P-28, P-34) | Ảnh kiểm chứng tích hợp trên bản công khai ở P-34. |
| Deploy Cloudflare Pages | Tự mở bản Pages và kiểm tra kết nối API trong Network. | Chuẩn bị cấu hình build, URL API và kiểm tra đường dẫn (P-29) | Kết nối Pages và Railway được kiểm chứng ở P-34. |
| Quản trị người dùng và ngân sách | Tự thử tạo, sửa và đổi vai trò tài khoản. Yêu cầu thêm Delete và góp ý hiển thị lý do khi nút bị khóa. Xác định thông tin cần có trên form ngân sách tháng. | User Accounts, xóa mềm tài khoản và Monthly Budget (P-30 đến P-32) | API hiện chỉ đọc được ngân sách của tháng hiện tại. |

## 6. Phản ánh

Claude giúp tôi dựng các màn frontend, nối API và chỉnh giao diện qua từng lượt. Tôi xác định luồng theo vai trò, góp ý cách hiển thị và tự thử những thao tác chính. Codex giúp tôi đối chiếu hành vi với mã và chạy lại các ca kiểm tra kỹ thuật.

Tôi từng thấy nút Back làm mất bộ lọc ở hàng chờ duyệt. Tôi yêu cầu giữ bộ lọc khi quay lại và tự thử lại với cả Approver lẫn Finance (P-23). Một lỗi khác chỉ lộ ra khi đọc thứ tự lưu: đổi danh mục có thể xóa mặt hàng cũ trước khi lưu xong danh mục và mặt hàng mới. Tôi yêu cầu lưu chúng cùng một giao dịch. Codex chạy lại bộ test và xác nhận ca giả lập lỗi vẫn giữ nguyên bản nháp (P-24).

Khi kiểm tra Dashboard, tôi đăng nhập trên Cloudflare Pages, đổi khoảng ngày để xem số liệu cập nhật và chụp tab Network. Ảnh ghi nhận frontend gọi API tổng hợp trên Railway và nhận `200 OK` (P-34). Việc này cho tôi một cách kiểm tra cụ thể sau khi đưa giao diện lên bản công khai.

Với các lượt sau, tôi sẽ tiếp tục giao từng màn hoặc từng luồng nhỏ, ghi kết quả mong đợi ngay trong prompt và tự kiểm tra trên trình duyệt. Khi kiểm tra bản công khai, tôi sẽ dùng Network để xác nhận frontend gọi đúng API Railway và ghi lại mã phản hồi.
