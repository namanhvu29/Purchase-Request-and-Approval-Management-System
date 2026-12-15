# AI Usage Log — Trang (Frontend and API Integration)

I used Claude Code (Claude Opus 5.5) to build and revise the frontend and connect it to the API. I used Codex to review code, run builds and tests, verify the deployed application, and update this log. Each prompt is quoted verbatim in Vietnamese, as I sent it; the rest of the log is in English.

## 1. Prompt log

### P-01 — 10 December 2026 — Understand my assignment
- **Prompt (verbatim, Vietnamese):**
  > tôi là Trang, hãy tổng hợp lại nhiệm vụ của tôi cho tôi
- **Outcome and assessment:** Claude outlined the frontend work, API integration, and deployment milestones. This helped me identify the tasks I owned.
- **Verification:** I compared the frontend tasks with the project documents.
- **Commit/PR:** Research only.

### P-02 — 10 December 2026 — Set up my AI log
- **Prompt (verbatim, Vietnamese):**
  > Vì tự ghi minh chứng sử dụng AI nên tôi cần bạn đề xuất những phần nào tôi nên ghi vào mục đó?
- **Outcome and assessment:** Claude set up the log. I asked it to group short follow-up prompts with their original entries so I could follow each conversation.
- **Verification:** I opened the file, checked that the prompts were grouped as requested, and compared the sections with the submission requirements.
- **Commit/PR:** `d643abb`.

### P-03 — 11 December 2026 — Review the project brief
- **Prompt (verbatim, Vietnamese):**
  > đọc README và các file md rồi tóm tắt project cho t
- **Outcome and assessment:** The summary helped me understand the purchasing workflow, the five roles, and the state of the frontend.
- **Verification:** I checked the frontend scope against issue #7.
- **Commit/PR:** Research only.

### P-04 — 11 December 2026 — Frontend shell, sign-in, and role-based navigation
- **Prompt (verbatim, Vietnamese):**
  > Dựng khung frontend chạy được trên máy cho t
- **Outcome and assessment:** Claude created the React/Vite frontend and also connected sign-in and role navigation. I kept both after testing them and requested visual changes in P-05.
- **Verification:** I signed in with all five demo accounts, checked the correct landing areas and menus, tried an incorrect password, and confirmed an Approver visiting `/requester` got a 403 page. Refresh preserved the session, and visiting a protected page after signing out returned me to sign-in.
- **Commit/PR:** `be9c361`, PR #25.

### P-05 — 11 December 2026 — English labels, icons, and colors
- **Prompt (verbatim, Vietnamese):**
  > Đổi hết ngôn ngữ trên giao diện về tiếng anh vì project đang làm là của học phần bằng SSI bằng tiếng anh. Phần Tiêu đề bỏ SSI-03, chỉ ghi tên đề tài, Bỏ chữ Demo ở phần tên vai trò đi
- **Outcome and assessment:** I kept the revised interface. The lighter shared background made the header and menu feel more consistent.
- **Verification:** I reopened sign-in and the Approver area and checked the English labels, menu icons, and matching colors.
- **Commit/PR:** `be9c361`, PR #25.

### P-06 — 12 December 2026 — Requester list
- **Prompt (verbatim, Vietnamese):**
  > Giờ làm FE-02 nhé. Trước mắt bạn làm giúp t trang danh sách đề xuất cho Requester, giữ giao diện tiếng Anh như FE-01.
- **Outcome and assessment:** I kept the list and asked to show Draft, Submitted, Returned, Approved, and Rejected in the filter.
- **Verification:** I signed in as Requester and tried all five filters.
- **Commit/PR:** `08679b2`, PR #27.

### P-07 — 12 December 2026 — New Request form
- **Prompt (verbatim, Vietnamese):**
  > Giờ làm giúp t form New Request cho Requester. Form có lý do mua, tên mặt hàng và số lượng. Nối API để bấm Save Draft thì lưu được bản nháp.
- **Outcome and assessment:** I asked for both actions so users could save work in progress or send a completed request immediately.
- **Verification:** Claude reported testing empty input, zero quantity, and a two-item draft against the API. My Requests showed the submission confirmation and a Submitted request in the screenshot.
- **Commit/PR:** `7dc75a9`, PR #27.

### P-08 — 12 December 2026 — Shorter list and request details
- **Prompt (verbatim, Vietnamese):**
  > Chỉnh bảng My Requests giúp t còn 3 cột Request, Status và Last updated. Cột Request hiện lý do tối đa 2 dòng. Còn muốn xem đầy đủ và chi tiết thì ấn vào request đó sẽ hiện ra 1 trang chi tiết gồm đầy đủ thông tin
- **Outcome and assessment:** I wanted a list that was easy to scan, with full reasons, items, quantities, and history available on demand.
- **Verification:** Claude reported that long text was shortened, rows opened the matching details, and returned requests showed the Approver's note and history.
- **Commit/PR:** `7dc75a9`, PR #27.

### P-09 — 12 December 2026 — Actions by request status
- **Prompt (verbatim, Vietnamese):**
  > Phần trang xem chi tiết request, phải tuỳ theo từng status. Nếu ở trạng thái Draft phải cho người dùng tới giao diện tạo request để có thể chỉnh sửa tiếp/ gửi/ cancel draft đó. Ở trạng thái Submitted thì không cho làm gì, chỉ chờ phê duyệt. Trạng thái Returned thì cần cho người dùng sửa lại request để gửi lại cho approver. Ở trạng thái Approved thì không làm gì, cho xem trạng thái đơn hàng/ request. Ở trạng thái Rejected cũng không làm gì.
- **Outcome and assessment:** I wanted the available actions to match the state of the request.
- **Verification:** I tested all five states. I edited, submitted, and deleted drafts, revised and resubmitted a returned request, checked that Submitted and Rejected were read-only, and viewed the progress of an Approved request.
- **Commit/PR:** `7dc75a9`, PR #27.

### P-10 — 12 December 2026 — Needs approval queue
- **Prompt (verbatim, Vietnamese):**
  > Giờ làm hàng chờ duyệt cho Approver nhé
- **Outcome and assessment:** I kept the queue and its Approve, Return, and Reject actions. A reason helps the Requester understand the decision and revise a returned request.
- **Verification:** I sent requests as Requester, tested all three decisions as Approver, checked required reasons and history, and resubmitted a returned request. I verified that an Approver could not decide on their own request.
- **Commit/PR:** `5658102`, PR #27.

### P-11 — 13 December 2026 — Initial quotation queue for Approver
- **Prompt (verbatim, Vietnamese):**
  > Giờ làm Quotation Approval Queue cho Approver nhé
- **Outcome and assessment:** I spotted the misleading sender label. The team later assigned price approval to Finance and kept the Approver responsible for needs approval.
- **Verification:** I inspected the queue and saw that Requested by still showed the request creator. The separate submission API was pending.
- **Commit/PR:** The team dropped this screen before committing it.

### P-12 — 13 December 2026 — Procurement list of approved requests
- **Prompt (verbatim, Vietnamese):**
  > tạm thời bỏ qua phần quotation của approver. Giờ t muốn làm từ phía Procurement Officer trước. Bước này làm giúp t màn hình danh sách đề xuất đã được duyệt nhu cầu, để nhân viên mua sắm chọn một đề xuất và bắt đầu nhập báo giá. Làm tới danh sách thôi nhé.
- **Outcome and assessment:** I chose a shorter table and preferred labels such as “2 quotations.” I later opted to keep Status as the filter label for consistency.
- **Verification:** I checked the new title and the removed column, then flagged the remaining “1 of 2–3” and “2 of 2–3” labels.
- **Commit/PR:** `c0beaa3`.

### P-13 — 13 December 2026 — Enter and compare quotations
- **Prompt (verbatim, Vietnamese):**
  > T muốn làm phần báo giá theo luồng này nhé:
  >
  > 1. Procurement Officer mở danh sách Approved Requests, chọn một đề xuất đã được duyệt nhu cầu, rồi nhập và lưu 2–3 báo giá ngay trong đề xuất đó.
  > 2. Khi đủ báo giá, PO vào Compare Quotations để so sánh nhà cung cấp, tiền hàng, thuế, phí giao, tổng tiền và thời gian giao. Nếu API có bước gửi duyệt riêng thì đặt nút Send for Approval ở cuối bảng. Nếu API tự đưa đề xuất vào hàng chờ khi đủ báo giá thì hiện Waiting for quotation approval.
  > 3. Approver mở Quotation Approval, xem bộ báo giá gắn với đề xuất đó và chọn một báo giá để duyệt. Chỉ Approver có quyền duyệt.
  > 4. Sau khi báo giá được duyệt, Procurement Officer mới lập Purchase Order từ báo giá đã chọn.
  >
  > Dùng lại đề xuất đã có xuyên suốt luồng này. Trước mắt làm phía Procurement Officer đến hết bước nhập và so sánh báo giá để t xem trước nhé.
- **Outcome and assessment:** I put the approved items and saved quotations beside the form so I could enter prices and check quantities without scrolling back and forth. I wanted Procurement to choose when to send the set to Finance.
- **Verification:** I opened Compare Quotations with two suppliers and checked the lead times and lowest-price and fastest-delivery indicators. Some columns were clipped. The submission API was still pending at this point.
- **Commit/PR:** `c0beaa3`.

### P-14 — 13 December 2026 — Send quotations to Finance
- **Prompt (verbatim, Vietnamese):**
  > Nam Anh xong backend rồi, nối nút gửi đi
- **Outcome and assessment:** Claude connected submission, locked edits while Finance was reviewing, and allowed a returned set to be revised and sent again.
- **Verification:** I tried sending a set from Compare Quotations as Procurement Officer.
- **Commit/PR:** `0033e19`.

### P-15 — 13 December 2026 — Finance quotation review
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t màn chi tiết duyệt giá của Finance Officer. Khi bấm một đề xuất trong hàng chờ, cho FO xem các báo giá, tổng tiền từng báo giá và ngân sách còn lại để đối chiếu, rồi chọn báo giá và bấm Approve Quotation. Dùng API nếu đã có. Nếu chưa có thì dùng dữ liệu mẫu để xem giao diện và để nút duyệt chưa bấm được. Lượt này chỉ làm màn chi tiết thôi nhé.
- **Outcome and assessment:** Reviewing the quotations beside the budget was useful. At this stage the displayed balance was labeled Sample data, while the API checked the actual budget on approval.
- **Verification:** I opened the review page as Finance and tried approving. Codex checked the sample-data label in the code.
- **Commit/PR:** `18875c5`, PR #31.

### P-16 — 13 December 2026 — Finance quotation queue
- **Prompt (verbatim, Vietnamese):**
  > (kèm ảnh mục Quotation Approval Queue còn trống) sao tôi vào thử không có gì
  > làm tiếp trang hàng chờ cho Finance đi
- **Outcome and assessment:** The queue shows sets sent by Procurement and defaults to pending approval, with filters for reviewing other records.
- **Verification:** I opened the queue as Finance and checked the request that Procurement had just sent.
- **Commit/PR:** `18875c5`, PR #31.

### P-17 — 13 December 2026 — Create Purchase Order
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t màn Create Purchase Order cho Procurement Officer. Chỉ cho vào màn này sau khi FO duyệt báo giá. Hiện sẵn nhà cung cấp, mặt hàng, số lượng và tổng tiền từ báo giá đã duyệt, rồi cho bấm Create Purchase Order để lưu qua API. Nếu API chưa có thì dựng giao diện trước và để nút chưa bấm được.
- **Outcome and assessment:** I wanted the form to prefill the approved terms and ask for confirmation before creating the order.
- **Verification:** I opened a request with an approved quotation and saw the selected quotation and Create Purchase Order action.
- **Commit/PR:** `18875c5`, PR #31.

### P-18 — 13 December 2026 — Two ways to create an order
- **Prompt (verbatim, Vietnamese):**
  > Sửa giúp t hai màn của Procurement Officer nhé:
  >
  > 1. Trang báo giá đã được Finance duyệt: Ẩn khung Add Supplier Quotation và nút Compare quotations. Giữ Saved Quotations để xem lại các báo giá, đánh dấu báo giá đã duyệt và để Create Purchase Order làm nút chính.
  > 2. Trang Purchase Orders: Thêm nút New Purchase Order. Khi bấm, cho chọn đề xuất đã được Finance duyệt giá và chưa có đơn hàng. Sau đó mở form Create Purchase Order hiện có, tự điền nhà cung cấp, mặt hàng, số lượng và giá từ báo giá đã duyệt.
  >
  > Cả hai chỗ dùng chung form và API tạo đơn. Tạo thành công thì mở chi tiết đơn vừa tạo. Dù tạo từ trang báo giá hay từ menu Purchase Orders, đơn đều phải xuất hiện trong cùng danh sách và vẫn thấy sau khi tải lại trang. Đề xuất đã có đơn thì bỏ khỏi danh sách chọn để tránh đặt trùng.
- **Outcome and assessment:** I wanted both entry points to create the same kind of order and update the same list. The form prefills the approved data and opens the new order details on success.
- **Verification:** I created orders from both entry points and still saw both orders after refreshing Purchase Orders.
- **Commit/PR:** `18875c5`, PR #31.

### P-19 — 14 December 2026 — Order navigation and Items table
- **Prompt (verbatim, Vietnamese):**
  > 1. Chỉnh màn Create Purchase Order giúp t. Back và Cancel quay về đúng nơi đã mở form: từ request thì về request đó, từ menu Purchase Orders thì về danh sách đơn. Tạo thành công thì vẫn mở chi tiết đơn vừa tạo.
  >
  >
  > 2. Phần Items trong Create đang có hai lớp khung. Giữ tiêu đề Items và bảng mặt hàng, bỏ viền bo quanh bảng bên trong. Giữ nguyên các cột và dữ liệu hiện có.
- **Outcome and assessment:** I preferred one way to return to request selection and a simpler table.
- **Verification:** I reported the incorrect Back destination and sent a screenshot of the double frame. After the fix, I tested Back and Cancel from both entry points and confirmed that each went to the expected screen.
- **Commit/PR:** `18875c5`, PR #31.

### P-20 — 14 December 2026 — Order confirmation
- **Prompt (verbatim, Vietnamese):**
  > Chỉnh phần cuối màn Create Purchase Order giúp t. Bỏ khoảng trắng thừa trong khung, đặt lời nhắc ngay trên hai nút Cancel và Create Purchase Order. Giữ nguyên nội dung lời nhắc và chức năng của hai nút nhé.
- **Outcome and assessment:** The reminder is most useful just before the user confirms. I kept a way to revisit quotations from the order.
- **Verification:** I opened the confirmation, saw the reminder, and canceled without creating an order. I also followed the quotation button and saw the approved quotation and View purchase order action.
- **Commit/PR:** `18875c5`, PR #31.

### P-21 — 14 December 2026 — Finance Return and Reject
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t nút Return và Reject cho Finance
- **Outcome and assessment:** Finance can review decisions and reasons after returning or rejecting a quotation set. Procurement can see the reason and revise a returned set.
- **Verification:** I tried both actions and confirmed that Finance and Procurement could see the relevant reason. Claude reported 29 passing backend tests.
- **Commit/PR:** `e150c11`, PR #35.

### P-22 — 14 December 2026 — Product categories and supplier matching
- **Prompt (verbatim, Vietnamese):**
  > 1. Nghiệp vụ của Requester: Sửa thêm mục danh mục sản phẩm, sẽ có vài danh mục sản phẩm ví dụ danh mục về giấy/bút/ghim.., danh mục về bàn/ghế..., danh mục về bàn phím/chuột/usb... bạn hãy gợi ý thêm cho tôi vài danh mục và cụ thể hóa xem từng danh mục có những mặt hàng gì, thêm một mục other cho phép Requester nhập. Nếu Requester chọn danh mục trước thì phần chọn item sẽ được chọn nhưng item trong danh mục đó (nếu không có thì chọn Other). Nếu Requester lựa chọn mặt hàng trước thì sẽ ánh xạ sang danh mục hàng tương ứng, nếu nhập hàng không có trong danh mục thì sẽ ánh xạ vào mục other, yêu câu Requester nhập vào other.
  > 2. Nghiệp vụ của PO:  PO sẽ có danh sách các nhà cung cấp tương ứng với từng danh mục sản phẩm, mỗi danh mục sản phẩm có tổi thiểu 3 nhà cung cấp. khi PO chọn nhà cung cấp cho từng danh mục hàng.
- **Outcome and assessment:** I chose one category per request. Selecting Other for a line preserves the request category, while selecting Other for the request opens free-text item fields. The backend checks catalog items and suppliers against the category, including XML imports.
- **Verification:** I tried multiple catalog items in Stationery, typed Laptop stand through item-level Other under Computer Accessories, and entered free-text items under category-level Other. I reopened the draft, approved the requests, and checked that Procurement saw matching suppliers.
- **Commit/PR:** `9c5f00f`, PR #35.

### P-23 — 14 December 2026 — Inline Other field and retained queue filters
- **Prompt (verbatim, Vietnamese):**
  > (kèm ảnh dòng Other với ô nhập tên nằm dưới, và ảnh Need Approval Queue) Sửa cho tôi những phần sau:
  >
  > 1. Khi chọn Other ở item để nhập tên thì chỉ cần để 1 dòng Gồm Other: tên item nhập.
  > 2. Ở màn hình danh sách cần duyệt của approver, khi tôi chọn status khác: ví dụ như all status và ấn vào xem chi tiết thì khi back lại vẫn ở all status chứ không phải nhảy về status waiting
- **Outcome and assessment:** I wanted to enter a custom item without a second row and return to the same queue view.
- **Verification:** I saw the inline Other field. I changed the filter, opened details, and clicked Back in both the Approver and Finance queues. Both retained the selected filter.
- **Commit/PR:** `9c5f00f`, `388fc66`, PR #35.

### P-24 — 15 December 2026 — Save category changes and items together
- **Prompt (verbatim, Vietnamese):**
  > Sửa giúp t lỗi mất mặt hàng khi đổi Category của đề xuất. Lưu danh mục và các mặt hàng trong cùng một giao dịch ở backend. Nếu bất kỳ bước nào lỗi, giữ nguyên danh mục và toàn bộ mặt hàng đã lưu trước đó để người dùng có thể thử lại. Kiểm tra bằng một ca lưu thất bại giữa chừng. Lượt này chỉ sửa luồng đổi danh mục nhé.
- **Outcome and assessment:** The new API validates the lines and replaces the category and items together. Saving a changed purchase reason remains a separate operation.
- **Verification:** Codex built the frontend and ran 34 passing backend tests. After a simulated write failure, the old category, lines, version, and history remained intact. Retrying the same change succeeded.
- **Commit/PR:** `8a6a3c1`, PR #36.

### P-25 — 15 December 2026 — Suppliers grouped by category
- **Prompt (verbatim, Vietnamese):**
  > làm cho tôi màn hình supplliers gồm các nhà cung cấp theo danh mục, trước tiên chỉ để xem. Làm cho tôi mỗi danh mục tầm 5 nhà cung cấp
- **Outcome and assessment:** Claude created groups, category filtering, and search. The migration brought each category to five sample suppliers.
- **Verification:** I tried the category filter and saw the suppliers for the category I selected.
- **Commit/PR:** `d86131c`, PR #37.

### P-26 — 15 December 2026 — Receiving and delivery history
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t màn Receiving & Reconciliation cho Finance Officer. Khi mở một đơn hàng, cho FO xem số lượng đã đặt, đã nhận và còn thiếu của từng mặt hàng, ghi nhận số lượng giao đợt này qua API, rồi xem lại lịch sử các đợt giao. Lượt này chỉ làm phần nhận hàng nhé.
- **Outcome and assessment:** Each delivery has its own record. The form checks that the number received is within the outstanding quantity.
- **Verification:** I opened an order received over two deliveries and saw 4 of 4 units received and zero missing on both lines.
- **Commit/PR:** `c3d4944`, PR #39.

### P-27 — 15 December 2026 — Confirm handover
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t phần Confirm Handover cho Finance Officer trên trang chi tiết nhận hàng. Chỉ cho xác nhận bàn giao khi đã nhận đủ tất cả mặt hàng. Khi bấm, mở hộp thoại xác nhận rồi lưu qua API. Sau khi lưu thành công, hiển thị người xác nhận và thời điểm bàn giao. Lượt này chỉ làm phần bàn giao nhé.
- **Outcome and assessment:** I wanted a clear condition for handover and a record I could find later.
- **Verification:** I confirmed handover and still saw the saved information after refreshing the order.
- **Commit/PR:** `c3d4944`, PR #39.

### P-28 — 15 December 2026 — Finance Dashboard layout
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t trang Dashboard trong menu Finance Officer. Lượt này chỉ dựng bố cục cho bộ lọc thời gian, các thẻ KPI, bảng tổng hợp và khu vực cho hai biểu đồ. Kiểm tra xem API dashboard đã có chưa và báo t API trả được những dữ liệu nào. Chưa cần làm chi tiết biểu đồ hay deploy nhé.
- **Outcome and assessment:** I kept the wide layout after reviewing the four KPI cards, two charts, and table. The initial view used placeholders while the API was pending.
- **Verification:** I opened the Dashboard at full width and checked the layout and the pending-data state.
- **Commit/PR:** `c3d4944`, PR #39.

### P-29 — 15 December 2026 — Cloudflare Pages setup
- **Prompt (verbatim, Vietnamese):**
  > Tạm để Dashboard chờ API của Kiên. Giờ kiểm tra giúp t cấu hình deploy frontend lên Cloudflare Pages. Chỉ t cần điền gì ở phần build, URL API Railway và kiểm tra mở trực tiếp các đường dẫn như /finance/receipts. Lượt này chuẩn bị cấu hình thôi, chưa publish nhé.
- **Outcome and assessment:** Claude documented the build settings, environment variable, CORS, and direct-link checks.
- **Verification:** Claude reported a local build using a sample Railway URL and checked direct navigation. I checked the live API connection in P-34.
- **Commit/PR:** `7aac571`, PR #39.

### P-30 — 15 December 2026 — Admin User Accounts
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t trang Users trong menu Admin. Hiện tên đăng nhập, tên hiển thị, vai trò và trạng thái tài khoản. Cho Admin tạo tài khoản, sửa thông tin, đổi vai trò và khóa hoặc mở khóa tài khoản. Dùng API hiện có. Nếu thiếu API cho thao tác nào thì báo t. Giữ giao diện tiếng Anh như các màn trước. Lượt này chỉ làm trang Users nhé.
- **Outcome and assessment:** Create, edit, and role changes worked. I noticed the delete action was missing. Locking was still pending at this stage.
- **Verification:** I created a test account, refreshed, and searched and filtered for it. I changed its name and role to Approver and signed in with the old password. I checked that it opened the Approver area and could not access Admin Users. I also tried invalid input and checked protection of the last Administrator.
- **Commit/PR:** `a6f67cf`, PR #44.

### P-31 — 15 December 2026 — Delete an account
- **Prompt (verbatim, Vietnamese):**
  > Thêm nút Delete vào trang User Accounts giúp t. Hỏi xác nhận trước khi gọi API xóa mềm. Xóa thành công thì cập nhật danh sách. Không cho xóa tài khoản đang đăng nhập hoặc Administrator cuối cùng.
- **Outcome and assessment:** I asked for a clear confirmation and for disabled buttons to explain why the action is unavailable.
- **Verification:** I reported the missing tooltip and deleted a test account. It disappeared from User Accounts and could no longer sign in.
- **Commit/PR:** `a6f67cf`, PR #44.

### P-32 — 15 December 2026 — Admin Monthly Budget
- **Prompt (verbatim, Vietnamese):**
  > Làm giúp t trang Monthly Budget trong menu Admin. Cho chọn tháng, năm và nhập mức ngân sách bằng VND để lưu qua API. Với tháng hiện tại, hiển thị số ngân sách API trả về. Nếu backend chưa cho đọc ngân sách của tháng khác, báo rõ trên form để người dùng biết. Lượt này chỉ làm màn Monthly Budget nhé.
- **Outcome and assessment:** The confirmation explains that the new amount replaces the previous one. The form discloses that the read endpoint only supports the current month.
- **Verification:** I saved this month's budget, refreshed, and saw the same amount.
- **Commit/PR:** `a6f67cf`, PR #44.

### P-33 — 15 December 2026 — Lock and unlock accounts
- **Prompt (verbatim, Vietnamese):**
  > Nam Anh thêm xong r
- **Outcome and assessment:** I kept Lock and Unlock so an Admin can temporarily suspend access. The page shows Active and Locked and protects accounts the Admin cannot lock.
- **Verification:** I locked a test account and confirmed that its correct password was rejected. After unlocking, I could sign in with the same password.
- **Commit/PR:** `a6f67cf`, PR #44.

### P-34 — 15 December 2026 — Connect the Finance Dashboard
- **Prompt (verbatim, Vietnamese):**
  > Kiên đã sửa api rồi, kiểm tra và kết nối lại

  > kiên sửa rồi đó
- **Outcome and assessment:** I kept the layout and connected the four KPIs, two charts, and category summary to the selected date range through the Finance summary API.
- **Verification:** I changed the date range on Cloudflare Pages and saw the figures update. My Network screenshot shows `GET /api/dashboard/fo/summary` calling Railway and returning `200 OK` for 1–15 December 2026. Claude separately reported local checks with several date ranges.
- **Commit/PR:** `919812e`, PR #39.

### P-35 — 15 December 2026 — Remove empty menu pages
- **Prompt (verbatim, Vietnamese):**
  > Bỏ hai màn đang trống giúp t: Budget Confirmation của Finance Officer và Dashboard của Approver. Cho Finance vào Quotation Approval Queue mặc định và chuyển link cũ /finance/budget về đó. Chuyển link cũ /approver/dashboard về Need Approval Queue. Giữ nguyên Dashboard của Finance, phần kiểm tra ngân sách khi duyệt báo giá và Monthly Budget của Admin nhé.
- **Outcome and assessment:** The menus now lead to pages that support each role's workflow.
- **Verification:** I opened both old URLs on the public deployment and confirmed that each redirected to the correct queue.
- **Commit/PR:** `cb83ad4`, PR #45.

### P-36 — 15 December 2026 — Combine duplicate items in saved requests
- **Prompt (verbatim, Vietnamese):**
  > Sửa form tạo và sửa đề xuất của Requester giúp t. Khi thêm lại cùng một mặt hàng, tự gộp thành một dòng và cộng số lượng. Ví dụ, Ink cartridge × 5 rồi thêm Ink cartridge × 3 thì còn một dòng Ink cartridge × 8. Với item có sẵn, so theo mã mặt hàng. Với item Other, chỉ gộp các dòng Other có cùng tên sau khi bỏ khoảng trắng thừa và bỏ qua hoa/thường.
  >
  > Lưu kết quả đã gộp ở backend để khi đề xuất sang màn báo giá, Procurement Officer chỉ cần nhập một đơn giá cho 8 món. Thử lưu nháp, mở lại, rồi gửi và duyệt đề xuất để kiểm tra màn báo giá hiện đúng một dòng. Với đề xuất cũ đã duyệt hoặc đã có báo giá, báo t cách xử lý trước khi sửa dữ liệu đã lưu nhé
- **Outcome and assessment:** I wanted one line and one unit price for the same item. The backend checks the combined quantity, and the form combines lines before saving.
- **Verification:** Codex built the frontend and ran all six targeted backend tests, including the Procurement pricing case. I reported that I still saw duplicate lines on the public version, which led to P-38.
- **Commit/PR:** `428b6e0`, PR #48.

### P-37 — 15 December 2026 — Highlight the lowest total and fastest delivery
- **Prompt (verbatim, Vietnamese):**
  > tôi muốn sửa thêm, phần tag Lowest total và Fastest delivery cho thành màu xanh lá. Và bên nào nhanh hơn (ví dụ như nova) thì ở lead time của nova sẽ màu xanh. Còn bên nào total ít hơn thì số tiền đó cũng là màu xanh
- **Outcome and assessment:** I wanted to spot both values quickly in the comparison table.
- **Verification:** I opened the deployed table and confirmed that the green values marked the lowest total and fastest delivery.
- **Commit/PR:** `5c155f4`, PR #48.

### P-38 — 15 December 2026 — Combine duplicates while editing
- **Prompt (verbatim, Vietnamese):**
  > sao tôi chạy trên trình duyệt thật vẫn chưa gộp các item trùng nhau vào
  >
  > tôi ấn Save rồi xem lại request vẫn chưa gộp
- **Outcome and assessment:** Claude changed the form to combine duplicates when I leave the row, with a message showing the new quantity. I wanted to check the result before saving.
- **Verification:** Claude reported that 5 ink cartridges plus 3 became 8 when leaving the row. I tried the deployed version and confirmed that duplicate rows combined and quantities added correctly.
- **Commit/PR:** `c1e23c9`, PR #49.

### P-39 — 15 December 2026 — Consistent Approved badges
- **Prompt (verbatim, Vietnamese):**
  > tại sao cùng là approved mà cái có màu xanh, cái màu xám
- **Outcome and assessment:** Different internal states had the same visible label. Claude applied the same green style to all Approved labels in the Approver queue.
- **Verification:** I checked the deployed queue and saw that the Approved badges were green.
- **Commit/PR:** `34c9260`, PR #49.

## 2. My contributions and AI assistance

| Area | What I did | AI assistance |
| --- | --- | --- |
| Sign-in and navigation | Tested all five roles, incorrect passwords, cross-role access, refresh, and sign-out. Requested English labels and visual changes. | Frontend shell, sign-in, routing, and layout (P-04–05). |
| Requester and Approver | Defined status filters and available actions. Tested drafts, submission, all three needs decisions, and resubmission. Reported the lost filter and duplicate items. | Request screens, approval queue, filters, and duplicate handling (P-06–10, P-22–24, P-36, P-38–39). |
| Quotations and orders | Chose the entry layout and separate submission action. Checked category filtering, Finance decisions, and creation from both order entry points. | Suppliers, quotation entry and comparison, approval, and purchase orders (P-12–25, P-37). |
| Receiving, Dashboard, and deployment | Checked multi-delivery history, handover after refresh, date filtering, and the live Railway response in Network. | Receiving, handover, Dashboard and integration, and deploy preparation (P-26–29, P-34). |
| Admin | Tested creating, editing, deleting, locking, and unlocking accounts. Saved and reloaded the monthly budget. | User Accounts and Monthly Budget (P-30–33). |

## 3. Examples of changes I requested

- **P-05:** I asked for English labels, clearer navigation icons, and a lighter shared background. I checked the revised sign-in and Approver views.
- **P-07:** I asked for immediate submission with confirmation alongside Save Draft. The screenshot shows the Submitted result.
- **P-08 and P-09:** I asked for a shorter list and state-specific actions on details. I tested the five Requester statuses.
- **P-19 and P-20:** I asked for context-aware Back and Cancel, a single frame around Items, and a reminder inside the confirmation dialog. I retested the navigation and cancellation.
- **P-23 and P-24:** I asked to preserve approval queue filters and save category changes atomically. I tested both filters, and Codex verified draft rollback with a simulated failure.
- **P-37 to P-39:** I asked for clearer quotation highlights, immediate duplicate feedback, and consistent Approved badges. I checked those changes on the deployed app.

## 4. Timeline

| Date | Work and evidence |
| --- | --- |
| 10 Dec | Assignment summary and AI log setup (P-01–02). |
| 11 Dec | Project review, frontend shell, sign-in, navigation, and English interface (P-03–05). |
| 12 Dec | Requester list, form and details, and Approver needs queue (P-06–10). |
| 13 Dec | Quotation workflow, Finance review, and first purchase order screens (P-11–18). |
| 14 Dec | Order UX, Finance decisions, categories, and queue filters (P-19–23). |
| 15 Dec | Category save fix, Suppliers, receiving, handover, Dashboard, Pages setup, Admin, and final UI and data fixes (P-24–39). |

## 5. Verification on the deployed app

On 15 December, I opened the Finance Dashboard on Cloudflare Pages, changed the date range, and saw the figures update. The Network screenshot shows the summary request going to Railway and receiving `200 OK` (P-34).

## 6. Reflection

Claude helped me get the frontend and API connections in place faster. At first, I sometimes asked for a whole workflow at once, and Claude moved on while I still wanted to check the previous screen. I found it easier to work on one screen at a time, try it myself, and send a screenshot with the specific change I wanted.

Some problems only showed up when I used the screen. For example, the approval queue lost its filter when I went back from a request. I asked Claude to fix it and tried it again with both Approver and Finance (P-23). Codex also pointed out that changing a category could leave the draft without its old items if saving failed partway through. I asked Claude to change how the data was saved, then asked Codex to rerun the rollback test (P-24).

Once the Dashboard was live, I signed in, changed the date range, and opened Network. I could see that Cloudflare Pages called Railway and received `200 OK` (P-34). Next time, I will keep working one screen at a time and test the main actions in the browser before I call the work finished.

<details>
<summary>Original Vietnamese prompts (verbatim evidence)</summary>

**P-01**

> tôi là Trang, hãy tổng hợp lại nhiệm vụ của tôi cho tôi

**P-02**

> Vì tự ghi minh chứng sử dụng AI nên tôi cần bạn đề xuất những phần nào tôi nên ghi vào mục đó?
> tạo đi

**P-03**

> đọc README và các file md rồi tóm tắt project cho t

**P-04**

> Dựng khung frontend chạy được trên máy cho t

**P-05**

> Đổi hết ngôn ngữ trên giao diện về tiếng anh vì project đang làm là của học phần bằng SSI bằng tiếng anh. Phần Tiêu đề bỏ SSI-03, chỉ ghi tên đề tài, Bỏ chữ Demo ở phần tên vai trò đi
> Giao diện hơi đơn giản. Tên vai trò như Approver nên để in đậm. Phần menu nên để thêm icon cho người dùng dễ sử dụng, thao tác
> phần menu nên để nền màu khác đi 1 tí
> Cả tiêu đề ở trên cũng nên cùng màu với menu, nhưng màu menu bạn vừa chỉnh chưa đẹp lăm. Hơi tối so với chữ

**P-06**

> Giờ làm FE-02 nhé. Trước mắt bạn làm giúp t trang danh sách đề xuất cho Requester, giữ giao diện tiếng Anh như FE-01.
> Vai trò requester chỉ gửi được đề xuất cho approver về tiêu chí cần thiết thôi. Còn PO mới là người gửi đề xuất về phần giá cho approver. Nên phần Status chỉ cần những trạng thái là Draft, Submitted, Returned-Need Change, aprroved thôi
> đúng rồi, vẫn có phần rejected

**P-07**

> Giờ làm giúp t form New Request cho Requester. Form có lý do mua, tên mặt hàng và số lượng. Nối API để bấm Save Draft thì lưu được bản nháp.
> phần tạo request nên có thêm nút submit nếu người dùng muốn gửi luôn, trước khi submit hiện câu hỏi có chắc chắn muốn submit không

**P-08**

> Chỉnh bảng My Requests giúp t còn 3 cột Request, Status và Last updated. Cột Request hiện lý do tối đa 2 dòng. Còn muốn xem đầy đủ và chi tiết thì ấn vào request đó sẽ hiện ra 1 trang chi tiết gồm đầy đủ thông tin

**P-09**

> Phần trang xem chi tiết request, phải tuỳ theo từng status. Nếu ở trạng thái Draft phải cho người dùng tới giao diện tạo request để có thể chỉnh sửa tiếp/ gửi/ cancel draft đó. Ở trạng thái Submitted thì không cho làm gì, chỉ chờ phê duyệt. Trạng thái Returned thì cần cho người dùng sửa lại request để gửi lại cho approver. Ở trạng thái Approved thì không làm gì, cho xem trạng thái đơn hàng/ request. Ở trạng thái Rejected cũng không làm gì.
> sao không có phần request nào trong trạng thái returned để tôi thử
> bên cạnh nút continue editing nên để thêm nút xoá ở cạnh luôn

**P-10**

> Giờ làm hàng chờ duyệt cho Approver nhé
> phần status này cần gì phải chia ra là need approved và quotation vì trên menu đã chia sẵn ra 2 mục rồi?

**P-11**

> Giờ làm Quotation Approval Queue cho Approver nhé
> phần quotation chỉ có PO mới dc gửi thôi
> vậy sao phần requested by vẫn ghi là requester

**P-12**

> tạm thời bỏ qua phần quotation của approver. Giờ t muốn làm từ phía Procurement Officer trước. Bước này làm giúp t màn hình danh sách đề xuất đã được duyệt nhu cầu, để nhân viên mua sắm chọn một đề xuất và bắt đầu nhập báo giá. Làm tới danh sách thôi nhé.
> Đổi tiêu đề Quotations thành Approved Requests, đổi  status need quotation thành Quotation progress và bỏ cột Need approved cho dễ đọc.
> phần status thêm cái All đi
> Đổi bộ lọc thành `Quotation progress`. Dùng `All`, `Not started`, `In progress` và `Ready to compare`. Trên từng dòng, hiện `1 quotation` hoặc `2 quotations` cho dễ đọc hơn `2 of 2–3`.

**P-13**

> T muốn làm phần báo giá theo luồng này nhé:
>
> 1. Procurement Officer mở danh sách Approved Requests, chọn một đề xuất đã được duyệt nhu cầu, rồi nhập và lưu 2–3 báo giá ngay trong đề xuất đó.
> 2. Khi đủ báo giá, PO vào Compare Quotations để so sánh nhà cung cấp, tiền hàng, thuế, phí giao, tổng tiền và thời gian giao. Nếu API có bước gửi duyệt riêng thì đặt nút Send for Approval ở cuối bảng. Nếu API tự đưa đề xuất vào hàng chờ khi đủ báo giá thì hiện Waiting for quotation approval.
> 3. Approver mở Quotation Approval, xem bộ báo giá gắn với đề xuất đó và chọn một báo giá để duyệt. Chỉ Approver có quyền duyệt.
> 4. Sau khi báo giá được duyệt, Procurement Officer mới lập Purchase Order từ báo giá đã chọn.
>
> Dùng lại đề xuất đã có xuyên suốt luồng này. Trước mắt làm phía Procurement Officer đến hết bước nhập và so sánh báo giá để t xem trước nhé.
> Màn Enter Quotations chia hai bên để Procurement Officer vừa nhập giá vừa đối chiếu đề xuất:
>
> * Bên trái: Lý do mua, người đề xuất, mặt hàng và số lượng đã duyệt. Bên dưới là các báo giá đã lưu, mỗi báo giá hiện tên nhà cung cấp và tổng tiền.
> * Bên phải: Chọn nhà cung cấp, nhập ngày hết hiệu lực, thời gian giao, đơn giá từng mặt hàng, thuế và phí giao. Tên hàng và số lượng lấy từ đề xuất đã duyệt. Tổng tiền hiện ngay để kiểm tra trước khi bấm Save Quotation.
>
> Mỗi lần lưu là một báo giá của một nhà cung cấp. Khi có 2–3 báo giá thì chuyển sang bước so sánh.
> T muốn PO chủ động gửi duyệt sau khi so sánh xong. Thêm nút Send for Quotation Approval ở cuối màn Compare Quotations, chỉ cho gửi khi có đủ 2–3 báo giá. Gửi cả bộ báo giá của đề xuất hiện tại để Approver xem và chọn.
> Nhóm tôi quyết định cho Approver duyệt phần nhu cầu thôi, xoá phần Quotation Approval Queue đi. Khi PO báo giá và ấn nút gửi thì chuyển qua cho FO so sánh với ngân sách hiện tại của công ty để duyệt. Sau khi được duyệt giá thì PO đặt hàng
> Giữ Compare Quotations là nút mở bảng so sánh cho PO. Trong bảng đó, thêm nút riêng Send to Finance for Approval để PO chủ động gửi bộ báo giá sau khi xem xong.
> làm nút thôi, Nam Anh đang làm backend phần đó, tí xong tôi sẽ báo bạn

**P-14**

> Nam Anh xong backend rồi, nối nút gửi đi

**P-15**

> Làm giúp t màn chi tiết duyệt giá của Finance Officer. Khi bấm một đề xuất trong hàng chờ, cho FO xem các báo giá, tổng tiền từng báo giá và ngân sách còn lại để đối chiếu, rồi chọn báo giá và bấm Approve Quotation. Dùng API nếu đã có. Nếu chưa có thì dùng dữ liệu mẫu để xem giao diện và để nút duyệt chưa bấm được. Lượt này chỉ làm màn chi tiết thôi nhé.

**P-16**

> (kèm ảnh mục Quotation Approval Queue còn trống) sao tôi vào thử không có gì
> làm tiếp trang hàng chờ cho Finance đi

**P-17**

> Làm giúp t màn Create Purchase Order cho Procurement Officer. Chỉ cho vào màn này sau khi FO duyệt báo giá. Hiện sẵn nhà cung cấp, mặt hàng, số lượng và tổng tiền từ báo giá đã duyệt, rồi cho bấm Create Purchase Order để lưu qua API. Nếu API chưa có thì dựng giao diện trước và để nút chưa bấm được.

**P-18**

> Sửa giúp t hai màn của Procurement Officer nhé:
>
> 1. Trang báo giá đã được Finance duyệt: Ẩn khung Add Supplier Quotation và nút Compare quotations. Giữ Saved Quotations để xem lại các báo giá, đánh dấu báo giá đã duyệt và để Create Purchase Order làm nút chính.
> 2. Trang Purchase Orders: Thêm nút New Purchase Order. Khi bấm, cho chọn đề xuất đã được Finance duyệt giá và chưa có đơn hàng. Sau đó mở form Create Purchase Order hiện có, tự điền nhà cung cấp, mặt hàng, số lượng và giá từ báo giá đã duyệt.
>
> Cả hai chỗ dùng chung form và API tạo đơn. Tạo thành công thì mở chi tiết đơn vừa tạo. Dù tạo từ trang báo giá hay từ menu Purchase Orders, đơn đều phải xuất hiện trong cùng danh sách và vẫn thấy sau khi tải lại trang. Đề xuất đã có đơn thì bỏ khỏi danh sách chọn để tránh đặt trùng.

**P-19**

> 1. Chỉnh màn Create Purchase Order giúp t. Back và Cancel quay về đúng nơi đã mở form: từ request thì về request đó, từ menu Purchase Orders thì về danh sách đơn. Tạo thành công thì vẫn mở chi tiết đơn vừa tạo.
>
>
> 2. Phần Items trong Create đang có hai lớp khung. Giữ tiêu đề Items và bảng mặt hàng, bỏ viền bo quanh bảng bên trong. Giữ nguyên các cột và dữ liệu hiện có.
> khi ấn vào nút new purchase order thì hiện ra danh sách các request đã được duyệt và chưa tạo order rồi thì khi chọn 1 trong những request đó rồi thì không cần choose another request nữa, nếu người dùng muốn chọn request khác thì back về màn hình danh sách các request đã được duyệt và chưa tạo order là được mà
> (kèm ảnh) để tên là nút back thôi
> (kèm ảnh) vẫn 2 khung item mà? ý tôi là chỉ cần để bảng ở trong kia thôi

**P-20**

> Chỉnh phần cuối màn Create Purchase Order giúp t. Bỏ khoảng trắng thừa trong khung, đặt lời nhắc ngay trên hai nút Cancel và Create Purchase Order. Giữ nguyên nội dung lời nhắc và chức năng của hai nút nhé.
> tôi nghĩ cho lời nhắc này vào khi ấn Create Purchase Order chứ không cần cho vào trang này đâu
> (kèm ảnh link "View the request’s quotations" ở chi tiết đơn) cho thành 1 nút đi

**P-21**

> Làm giúp t nút Return và Reject cho Finance
> Là giờ Finance từ chối/ trả lại thì cả PO và Finance đều không xem được đề xuất đó nữa à
> Nam Anh sửa rồi, kiểm tra lại
> (kèm ảnh bộ lọc Status của Quotation Approval Queue) danh sách này cũng phải hiện những quotation bị trả về chứ

**P-22**

> 1. Nghiệp vụ của Requester: Sửa thêm mục danh mục sản phẩm, sẽ có vài danh mục sản phẩm ví dụ danh mục về giấy/bút/ghim.., danh mục về bàn/ghế..., danh mục về bàn phím/chuột/usb... bạn hãy gợi ý thêm cho tôi vài danh mục và cụ thể hóa xem từng danh mục có những mặt hàng gì, thêm một mục other cho phép Requester nhập. Nếu Requester chọn danh mục trước thì phần chọn item sẽ được chọn nhưng item trong danh mục đó (nếu không có thì chọn Other). Nếu Requester lựa chọn mặt hàng trước thì sẽ ánh xạ sang danh mục hàng tương ứng, nếu nhập hàng không có trong danh mục thì sẽ ánh xạ vào mục other, yêu câu Requester nhập vào other.
> 2. Nghiệp vụ của PO:  PO sẽ có danh sách các nhà cung cấp tương ứng với từng danh mục sản phẩm, mỗi danh mục sản phẩm có tổi thiểu 3 nhà cung cấp. khi PO chọn nhà cung cấp cho từng danh mục hàng.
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

**P-23**

> (kèm ảnh dòng Other với ô nhập tên nằm dưới, và ảnh Need Approval Queue) Sửa cho tôi những phần sau:
>
> 1. Khi chọn Other ở item để nhập tên thì chỉ cần để 1 dòng Gồm Other: tên item nhập.
> 2. Ở màn hình danh sách cần duyệt của approver, khi tôi chọn status khác: ví dụ như all status và ấn vào xem chi tiết thì khi back lại vẫn ở all status chứ không phải nhảy về status waiting
> (kèm ảnh Quotation Approval Queue của Finance) màn hình danh sách cần duyệt này của finance tôi cũng muốn giữ nguyên status khi back lại giống của approver bạn đã sửa

**P-24**

> Sửa giúp t lỗi mất mặt hàng khi đổi Category của đề xuất. Lưu danh mục và các mặt hàng trong cùng một giao dịch ở backend. Nếu bất kỳ bước nào lỗi, giữ nguyên danh mục và toàn bộ mặt hàng đã lưu trước đó để người dùng có thể thử lại. Kiểm tra bằng một ca lưu thất bại giữa chừng. Lượt này chỉ sửa luồng đổi danh mục nhé.

**P-25**

> làm cho tôi màn hình supplliers gồm các nhà cung cấp theo danh mục, trước tiên chỉ để xem. Làm cho tôi mỗi danh mục tầm 5 nhà cung cấp

**P-26**

> Làm giúp t màn Receiving & Reconciliation cho Finance Officer. Khi mở một đơn hàng, cho FO xem số lượng đã đặt, đã nhận và còn thiếu của từng mặt hàng, ghi nhận số lượng giao đợt này qua API, rồi xem lại lịch sử các đợt giao. Lượt này chỉ làm phần nhận hàng nhé.

**P-27**

> Làm giúp t phần Confirm Handover cho Finance Officer trên trang chi tiết nhận hàng. Chỉ cho xác nhận bàn giao khi đã nhận đủ tất cả mặt hàng. Khi bấm, mở hộp thoại xác nhận rồi lưu qua API. Sau khi lưu thành công, hiển thị người xác nhận và thời điểm bàn giao. Lượt này chỉ làm phần bàn giao nhé.

**P-28**

> Làm giúp t trang Dashboard trong menu Finance Officer. Lượt này chỉ dựng bố cục cho bộ lọc thời gian, các thẻ KPI, bảng tổng hợp và khu vực cho hai biểu đồ. Kiểm tra xem API dashboard đã có chưa và báo t API trả được những dữ liệu nào. Chưa cần làm chi tiết biểu đồ hay deploy nhé.

**P-29**

> Tạm để Dashboard chờ API của Kiên. Giờ kiểm tra giúp t cấu hình deploy frontend lên Cloudflare Pages. Chỉ t cần điền gì ở phần build, URL API Railway và kiểm tra mở trực tiếp các đường dẫn như /finance/receipts. Lượt này chuẩn bị cấu hình thôi, chưa publish nhé.

**P-30**

> Làm giúp t trang Users trong menu Admin. Hiện tên đăng nhập, tên hiển thị, vai trò và trạng thái tài khoản. Cho Admin tạo tài khoản, sửa thông tin, đổi vai trò và khóa hoặc mở khóa tài khoản. Dùng API hiện có. Nếu thiếu API cho thao tác nào thì báo t. Giữ giao diện tiếng Anh như các màn trước. Lượt này chỉ làm trang Users nhé.

**P-31**

> Thêm nút Delete vào trang User Accounts giúp t. Hỏi xác nhận trước khi gọi API xóa mềm. Xóa thành công thì cập nhật danh sách. Không cho xóa tài khoản đang đăng nhập hoặc Administrator cuối cùng.

**P-32**

> Làm giúp t trang Monthly Budget trong menu Admin. Cho chọn tháng, năm và nhập mức ngân sách bằng VND để lưu qua API. Với tháng hiện tại, hiển thị số ngân sách API trả về. Nếu backend chưa cho đọc ngân sách của tháng khác, báo rõ trên form để người dùng biết. Lượt này chỉ làm màn Monthly Budget nhé.

**P-33**

> Nam Anh thêm xong r

**P-34**

> Kiên đã sửa api rồi, kiểm tra và kết nối lại
> kiên sửa rồi đó

**P-35**

> Bỏ hai màn đang trống giúp t: Budget Confirmation của Finance Officer và Dashboard của Approver. Cho Finance vào Quotation Approval Queue mặc định và chuyển link cũ /finance/budget về đó. Chuyển link cũ /approver/dashboard về Need Approval Queue. Giữ nguyên Dashboard của Finance, phần kiểm tra ngân sách khi duyệt báo giá và Monthly Budget của Admin nhé.

**P-36**

> Sửa form tạo và sửa đề xuất của Requester giúp t. Khi thêm lại cùng một mặt hàng, tự gộp thành một dòng và cộng số lượng. Ví dụ, Ink cartridge × 5 rồi thêm Ink cartridge × 3 thì còn một dòng Ink cartridge × 8. Với item có sẵn, so theo mã mặt hàng. Với item Other, chỉ gộp các dòng Other có cùng tên sau khi bỏ khoảng trắng thừa và bỏ qua hoa/thường.
>
> Lưu kết quả đã gộp ở backend để khi đề xuất sang màn báo giá, Procurement Officer chỉ cần nhập một đơn giá cho 8 món. Thử lưu nháp, mở lại, rồi gửi và duyệt đề xuất để kiểm tra màn báo giá hiện đúng một dòng. Với đề xuất cũ đã duyệt hoặc đã có báo giá, báo t cách xử lý trước khi sửa dữ liệu đã lưu nhé

**P-37**

> tôi muốn sửa thêm, phần tag Lowest total và Fastest delivery cho thành màu xanh lá. Và bên nào nhanh hơn (ví dụ như nova) thì ở lead time của nova sẽ màu xanh. Còn bên nào total ít hơn thì số tiền đó cũng là màu xanh

**P-38**

> sao tôi chạy trên trình duyệt thật vẫn chưa gộp các item trùng nhau vào
>
> tôi ấn Save rồi xem lại request vẫn chưa gộp

**P-39**

> tại sao cùng là approved mà cái có màu xanh, cái màu xám

</details>
