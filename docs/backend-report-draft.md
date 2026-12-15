# Bản thảo phần backend SSI-03 cho báo cáo và bảo vệ

**Người phụ trách nội dung:** Nam Anh (Mạnh đồng bộ với hiện trạng `main` `490a20a` ngày 15/12/2026). **Trạng thái:** đã đối chiếu với mã nguồn trên `main` và kết quả kiểm chứng Railway + Cloudflare Pages trong `tests/deployment-verification.md`; phần ảnh chụp Swagger/Network tab sẽ ghép nốt khi quay video demo `QA-05`.

## 1. Kiến trúc backend và dữ liệu

Backend là ASP.NET Core 10 Minimal API. `Program.cs` cấu hình JWT Bearer, chính sách vai trò, CORS, Problem Details, OpenAPI/Swagger và ánh xạ endpoint. Các nhóm endpoint nghiệp vụ được tách thành `RequestEndpoints` (đề xuất, dòng hàng, danh mục sản phẩm, duyệt nhu cầu, lịch sử), `QuotationEndpoints` & `QuotationXmlEndpoints` (nhà cung cấp, báo giá JSON/XML+XSD, kiểm tra và trừ ngân sách tháng), `OrderEndpoints` (PO, nhận hàng, bàn giao, chuyển chứng từ, đóng), `FoDashboardEndpoints` (KPI, chi tiết phân bổ, xuất CSV) và `UserManagementEndpoints` (quản lý và khóa tài khoản Admin). `RequestDbContext` dùng Entity Framework Core với 8 migration PostgreSQL: `InitialRequests`, `SupplierQuotations`, `OrdersAndReceiving`, `ProductCategories`, `AdminUsers`, `BudgetOnlyApproval`, `AccountLocking`, `MoreSampleSuppliers`; SQLite chỉ phục vụ phát triển và test cục bộ.

```mermaid
flowchart LR
    UI[Frontend React] -->|HTTPS + JSON + Bearer token| API[ASP.NET Core 10 API]
    API -->|EF Core + migration| DB[(PostgreSQL)]
    API -->|Problem Details| UI
    API -->|OpenAPI| SW[Swagger UI]
```

Sơ đồ trên mô tả kiến trúc đã triển khai giữa Cloudflare Pages (`https://purchase-request-and-approval-management-system.pages.dev`) và Railway (`https://purchase-request-and-approval-management-system-production.up.railway.app`); xem kết quả kiểm chứng trong `tests/deployment-verification.md`.

## 2. Xác thực, phân quyền và kiểm soát lỗi

API xác thực bằng JWT Bearer. Khi đăng nhập, server kiểm tra mật khẩu với PBKDF2-HMAC-SHA256 (210.000 vòng, salt 16 byte, khóa dẫn xuất 32 byte), sau đó cấp token chứa username, tên hiển thị và một vai trò. Các thao tác nghiệp vụ yêu cầu token; `/health` và `/api/auth/login` là công khai. Cấu hình ngoài Development cần issuer, audience, signing key dài ít nhất 32 byte và đủ năm tài khoản có hash. Tài khoản demo sinh từ `Auth__DemoPassword` chỉ dùng trong Development. Nơi lưu tài khoản lâu dài chưa được thống nhất với Kiên.

| Vai trò | Quyền chính đang triển khai | Giới hạn cần nêu khi bảo vệ |
| --- | --- | --- |
| Requester | Lập đề xuất, sửa dòng/lý do khi `Draft` hoặc `Returned`, gửi đề xuất và xem dữ liệu của mình | Không tự duyệt, tạo báo giá/PO hoặc ghi nhận hàng |
| Approver | Xem đề xuất đã gửi; duyệt/trả/từ chối nhu cầu | Không được duyệt đề xuất của mình; không duyệt báo giá |
| Procurement Officer | Xem đề xuất từ `NeedApproved`; quản lý nhà cung cấp/báo giá, chủ động gửi hoặc gửi lại báo giá và lập một PO | Không xác nhận ngân sách, không duyệt báo giá, không ghi biên nhận |
| Finance Officer | Xem đề xuất từ `QuotationSubmitted`; xác nhận ngân sách tháng và duyệt/trả/từ chối báo giá (trừ ngân sách nguyên tử); ghi biên nhận, ký bàn giao, chuyển chứng từ, đóng; xem Dashboard & xuất CSV | Không lập PO hoặc duyệt nhu cầu |
| Administrator | Cấu hình ngân sách tháng, quản lý/khóa tài khoản (`/api/admin/users`) và kiểm tra quyền admin | Không tham gia duyệt nghiệp vụ hoặc lập đề xuất |

Backend kiểm tra cả **vai trò** và **trạng thái/quyền sở hữu bản ghi**. Ví dụ, endpoint xem báo giá dùng cùng quy tắc hiển thị như xem đề xuất; đề xuất `Draft` của người khác bị ẩn bằng `404`. Khi Approver tự lập đề xuất, API chặn tự duyệt bằng `403`. Các thao tác sửa và chuyển trạng thái nhận `version`; nếu phiên bản cũ hoặc trạng thái không hợp lệ thì trả `409` để client tải lại trước khi thử tiếp.

Lỗi dùng `application/problem+json` với `status`, `title` và `traceId`: `400` cho dữ liệu/truy vấn sai, `401` cho token/đăng nhập sai, `403` cho quyền sai, `404` cho tài nguyên không tồn tại hoặc bị ẩn, `409` cho xung đột trạng thái/phiên bản/trùng lặp/số lượng. JSON sai cấu trúc hoặc `page=abc` trả `400`. OpenAPI nêu Bearer scheme, tham số, nội dung phản hồi và mã thành công/lỗi; Swagger UI ở `/swagger` và JSON ở `/openapi/v1.json` chỉ mở mặc định trong Development. Ngoài Development phải bật `ApiDocs__Enabled=true` có chủ đích.

## 3. Quy trình trạng thái và lịch sử

`PurchaseRequest.Status` hiện có **12 trạng thái**. `Returned` đưa đề xuất về người lập sửa; `QuotationSubmitted` cho biết Procurement đã gửi báo giá cho Finance; `QuotationReturned` đưa báo giá về Procurement sửa/thay; `Rejected` và `Closed` là trạng thái kết thúc. Trình tự chính:

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Submitted: Requester gửi
    Submitted --> Returned: Approver trả nhu cầu
    Returned --> Submitted: Requester sửa và gửi lại
    Submitted --> Rejected: Approver từ chối
    Submitted --> NeedApproved: Approver duyệt nhu cầu
    NeedApproved --> QuotationSubmitted: Procurement gửi 2–3 báo giá
    QuotationSubmitted --> QuotationReturned: Finance trả báo giá
    QuotationReturned --> QuotationSubmitted: Procurement gửi lại 2–3 báo giá
    QuotationSubmitted --> Rejected: Finance từ chối báo giá
    QuotationSubmitted --> QuoteApproved: Finance xác nhận và chọn báo giá
    QuoteApproved --> Ordered: Procurement lập PO
    Ordered --> PartiallyReceived: Finance nhận thiếu
    Ordered --> Received: Finance nhận đủ
    PartiallyReceived --> Received: Finance nhận đủ các đợt còn lại
    Received --> Closed: Ký bàn giao và chuyển chứng từ
```

Mỗi thao tác thay đổi tăng `version`, cập nhật thời gian và thêm bản ghi `request_history` với `actorId`, `action`, trạng thái trước/sau, lý do nếu có, phiên bản, thời gian và `snapshotJson`. Bản nháp bị xóa mềm để không mất lịch sử. Snapshot của các thao tác đề xuất là chi tiết đề xuất; các bước báo giá/PO ghi snapshot dữ liệu liên quan của thao tác. Khi trình bày, mở endpoint `/api/requests/{id}/history` để chỉ ra ai thực hiện từng bước.

## 4. Nhóm API và quy tắc nghiệp vụ

Backend ánh xạ **36 endpoint** gồm health/auth/admin, đề xuất, nhà cung cấp/báo giá/cấu hình và PO/nhận hàng. Danh sách đường dẫn, JSON đầu vào/đầu ra và mã lỗi chi tiết nằm ở `docs/api-contract.md` và Swagger; bảng sau dùng cho phần tổng quan báo cáo.

| Nhóm | Đường dẫn tiêu biểu | Quy tắc nổi bật |
| --- | --- | --- |
| Xác thực | `POST /api/auth/login`, `GET /api/auth/me` | Token Bearer và profile theo vai trò |
| Đề xuất và duyệt nhu cầu | `GET/POST /api/requests`, `PATCH/DELETE /api/requests/{id}`, `/lines`, `/submit`, `/approve-need`, `/return`, `/reject`, `/history` | Chỉ sửa khi `Draft`/`Returned`; cần ít nhất một dòng khi gửi; chặn tự duyệt |
| Nhà cung cấp và báo giá | `GET/POST /api/suppliers`, `/quotations`, `/quotations/compare`, `/financial-check`, `/approve` | Tối đa ba báo giá, tối thiểu hai bản hợp lệ khi duyệt; so sánh giá gồm tiền hàng, thuế và phí vận chuyển |
| Quản lý tài khoản & Ngân sách | `GET/POST/PUT/DELETE /api/admin/users`, `/lock`, `/unlock`, `PUT /api/config/budgets/{monthKey}` | Admin quản lý user (`AuthVersion` vô hiệu hóa token cũ, cấm tự khóa/xóa Admin cuối); đặt ngân sách tháng |
| XML & Dashboard FO | `POST .../quotations/import-xml`, `GET .../export-xml`, `GET /api/dashboard/fo/{summary,details,export}` | Kiểm tra XSD 1.0 + chống XXE trước khi ghi DB; tổng hợp KPI, phân bổ thuế/phí và xuất CSV UTF-8 |
| PO và nhận hàng | `GET/POST /api/requests/{id}/order`, `/receipts`, `/handover`, `/document-transfer`, `/close` | Một PO/đề xuất; nhận đúng dòng, không vượt số lượng đặt hoặc duyệt; chỉ đóng sau khi nhận đủ và hoàn tất hai chứng từ |

Danh sách đề xuất hỗ trợ lọc trạng thái, tìm theo lý do/tên hàng, sắp xếp và phân trang `pageSize` tối đa 100. Backend lọc dữ liệu theo quyền trước khi tìm/đếm và dùng ID làm khóa sắp xếp phụ để các trang ổn định. Danh sách nhà cung cấp hỗ trợ tìm theo mã/tên. Báo giá theo một đề xuất chỉ có tối đa ba bản nên không phân trang.

PO được tạo từ báo giá đã chọn và lưu bản chụp nhà cung cấp, tên hàng, số lượng, đơn giá, thuế/phí và tổng tiền. Mỗi đợt nhận hàng tham chiếu đúng PO line; API tính `receivedQuantity` và `remainingQuantity`. Khi tổng nhận chưa đủ, đề xuất ở `PartiallyReceived`; khi đủ chuyển `Received`. Finance chỉ được ký bàn giao khi nhận đủ, sau đó chuyển chứng từ rồi mới đóng thành `Closed`. Test hiện có kiểm tra PO thứ hai, sai dòng, vượt số lượng ở một hoặc nhiều đợt, phiên bản cũ và đóng sớm.

**Phạm vi & Lưu ý đã cập nhật:** Bảng `ApprovalLimits` đã được loại bỏ ở PR `#42`; hệ thống hiện kiểm soát trực tiếp theo ngân sách tháng (`MonthlyBudgets`) với cập nhật điều kiện nguyên tử (`ExecuteUpdateAsync`) khi Finance duyệt báo giá để chống duyệt trùng làm âm ngân sách. Tính năng XML/XSD (`QuotationXml.cs`), quản lý user (`UserManagement.cs`) và API Dashboard FO (`FoDashboardEndpoints.cs`) đều đã được triển khai và kiểm chứng.

## 5. Bằng chứng hiện có và tư liệu bổ sung

- Kiểm thử cục bộ: .NET 10 build **0 cảnh báo, 0 lỗi**; **42/42 xUnit test đạt** trên SQLite cục bộ (bao phủ JWT/5 vai trò, quản lý/khóa user Admin, danh mục sản phẩm, đề xuất, báo giá JSON & XML/XSD, trừ ngân sách tháng, PO, nhận nhiều đợt, Dashboard FO và các ca âm tính).
- Kiểm chứng trên môi trường triển khai (15/12/2026 — `tests/deployment-verification.md`):
  - URL Backend Railway: `https://purchase-request-and-approval-management-system-production.up.railway.app` (`/health`, `/swagger/index.html`, `/openapi/v1.json` đều trả `200 OK`).
  - URL Frontend Cloudflare Pages: `https://purchase-request-and-approval-management-system.pages.dev` (CORS preflight `204`, deep-link `200 OK`).
  - `smoke-test-api.ps1`: **11/11 Passed** (5 vai trò, phân quyền `401`/`403`, đọc/ghi PostgreSQL).
  - `e2e-verify-deployed.ps1`: **17/17 Passed** (Request `887d899d-0bec-410f-a0c2-71de3d813466` đi xuyên suốt từ `Draft` → XML/XSD → `QuoteApproved` → `Ordered` → `PartiallyReceived` → `Closed`, lưu 19 audit events và cập nhật Dashboard CSV).
- Tư liệu cần chụp bổ sung khi quay video `QA-05`: ảnh chụp trang `/swagger` trên Railway, ảnh tab Network khi thao tác trên Cloudflare Pages, và bảng đối chiếu số liệu tính tay từ Kiên (`DB-05`).

## 6. Lời trình bày phần backend trong demo

| Bước | Ai thao tác | Nội dung Nam Anh giải thích | Dấu hiệu cần chỉ ra |
| --- | --- | --- | --- |
| 1. Đăng nhập | Năm vai trò | JWT chứa vai trò; backend kiểm tra quyền, không chỉ ẩn nút ở frontend | `/api/auth/me` đúng role; một thao tác trái quyền trả `403` |
| 2. Tạo và gửi đề xuất | Requester | Dòng hàng chỉ có tên/số lượng; `version` chống ghi đè; gửi cần ít nhất một dòng | `Draft` → `Submitted`, history có actor và version |
| 3. Duyệt nhu cầu | Approver | Không tự duyệt; có thể trả lại để sửa hoặc từ chối dứt điểm | `NeedApproved`, hoặc `Returned`/`Rejected` khi minh họa ca âm tính |
| 4. Báo giá và tài chính | Procurement, Finance | Hai đến ba báo giá (JSON hoặc XML qua XSD), so sánh tổng tiền; Finance kiểm tra và trừ ngân sách tháng nguyên tử khi duyệt | `QuoteApproved`, `selectedQuotationId`; thiếu ngân sách chuyển `QuotationReturned` |
| 5. PO | Procurement | Chỉ một PO, số lượng và đơn giá lấy từ báo giá đã duyệt | `Ordered`, PO line và `grandTotal`; PO thứ hai trả `409` |
| 6. Nhận và đóng | Finance | Nhận nhiều đợt không vượt số lượng; cần nhận đủ, ký bàn giao, chuyển chứng từ | `PartiallyReceived` → `Received` → `Closed`; `remainingQuantity` về 0 |
| 7. Kiểm chứng | Cả nhóm | Truy vết UI → API → PostgreSQL và history | Network tab, request ID, dữ liệu giữ nguyên sau tải lại, migration và báo cáo khớp |

## 7. Câu hỏi bảo vệ dự kiến

1. **Vì sao không kiểm ngân sách khi duyệt nhu cầu?** Đề xuất ban đầu chưa có giá. Giá trị tiền chỉ xác định sau khi có báo giá; Finance kiểm tra trước bước duyệt báo giá.
2. **Vì sao cần `version`?** Client gửi phiên bản đã đọc. Backend so sánh trước khi sửa/chuyển trạng thái; khác phiên bản trả `409` để tránh ghi đè dữ liệu mới hơn.
3. **Điều gì chặn nhận thừa hàng?** Mỗi receipt line phải thuộc PO; số lượng dương và tổng qua mọi đợt không vượt số lượng PO hoặc số lượng đề xuất đã duyệt.
4. **Vì sao có hai trạng thái Returned?** `Returned` trả đề xuất cho Requester sửa nhu cầu; `QuotationReturned` trả khâu báo giá cho Procurement. Tách hai đường giúp không cho sửa nhu cầu sau khi đã duyệt.
5. **Phân quyền ở đâu?** JWT role policy chặn nhóm thao tác; handler còn kiểm tra người lập, người duyệt ban đầu, trạng thái và quyền xem bản ghi. Test có các ca `403` và `404`.
6. **Giới hạn hiện tại là gì?** Phạm vi hiện giới hạn trong một phòng ban và tiền tệ `VND`; phần thanh toán sau chuyển chứng từ và tồn kho sau bàn giao nằm ngoài phạm vi bài toán đã thống nhất.

**Bản này là nội dung chuẩn bị trong repo cho Mạnh; chưa gửi trực tiếp hoặc tuyên bố đã được Mạnh duyệt.**
