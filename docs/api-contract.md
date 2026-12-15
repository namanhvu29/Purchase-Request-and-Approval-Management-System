# Hợp đồng API SSI-03 — trạng thái backend hiện tại

**Trạng thái:** cập nhật 13/12/2026 trên nhánh `feat/issue-6-api-docs`; các endpoint dưới đây đã có mã chạy. Mô tả phản ánh backend hiện tại, chưa phải hợp đồng tích hợp cuối cùng với Trang và Kiên. Xem `be05-integration-contract-review.md` để biết các điểm đang chờ xác nhận.

## Quy ước đang triển khai

- Base path: `/api`. JSON dùng `camelCase`, UTF-8.
- API trả `application/problem+json` cho lỗi. Endpoint cần đăng nhập nhận header `Authorization: Bearer <accessToken>`.
- `401` nghĩa là chưa đăng nhập hoặc token không hợp lệ; `403` nghĩa là đã đăng nhập nhưng sai vai trò hoặc quyền trên bản ghi. Lỗi dữ liệu, không tìm thấy và xung đột dùng mã HTTP riêng; bước Finance trả báo giá do thiếu ngân sách là một chuyển trạng thái thành công (`200` + `QuotationReturned`).
- Tài khoản demo gồm năm vai trò: `Requester`, `Approver`, `ProcurementOfficer`, `FinanceOfficer`, `Administrator`. Phương thức JWT Bearer và cách cấp tài khoản hiện là lựa chọn triển khai của bản đầu, chờ nhóm xác nhận tại `decisions.md`.

## Endpoint đã triển khai

### `POST /api/auth/login`

Vai trò: công khai. Trạng thái nghiệp vụ trước/sau: không đổi.

Request:

```json
{"username":"requester","password":"<mật khẩu demo cấu hình tại máy chạy>"}
```

Response `200`:

```json
{
  "accessToken": "<JWT>",
  "tokenType": "Bearer",
  "expiresAtUtc": "2026-12-08T12:00:00Z",
  "user": {"username":"requester","displayName":"Demo Requester","role":"Requester"}
}
```

Lỗi: `400` nếu JSON sai cấu trúc; `401` nếu thiếu/sai thông tin đăng nhập. Thông báo không tiết lộ tên tài khoản có tồn tại hay không.

### `GET /api/auth/me`

Vai trò: mọi tài khoản đã đăng nhập. Request body: không có. Trạng thái nghiệp vụ trước/sau: không đổi.

Response `200`:

```json
{"username":"requester","displayName":"Demo Requester","role":"Requester"}
```

Lỗi: `401` nếu thiếu/token không hợp lệ hoặc đã hết hạn.

### `GET /api/admin/access-check`

Vai trò: chỉ `Administrator`. Endpoint kiểm tra chính sách phân quyền của nền tảng, chưa phải chức năng quản lý tài khoản. Request body: không có. Response `200`: `{"allowed":true}`. Lỗi: `401` nếu chưa đăng nhập, `403` nếu vai trò khác. Trạng thái nghiệp vụ trước/sau: không đổi.

### Admin user management

All endpoints below require an Administrator Bearer token. Usernames are normalized to lowercase and are immutable; they contain 3–100 characters (`a-z`, `0-9`, `.`, `_`, `-`). Responses never contain a password or password hash.

| Endpoint | Input | Success |
| --- | --- | --- |
| `GET /api/admin/users` | None | `200`: active user array ordered by username. |
| `GET /api/admin/users/{username}` | Username in path | `200`: one active user. |
| `POST /api/admin/users` | `{ "username": "new.user", "displayName": "New User", "role": "Requester", "password": "..." }` | `201`: user and `Location` header. |
| `PUT /api/admin/users/{username}` | `{ "displayName": "New Name", "role": "Approver", "password": null, "version": 1 }` | `200`: updated user. Omit or set `password` to `null` to keep it. |
| `PUT /api/admin/users/{username}/lock` | `{ "version": 1 }` | `200`: account with `isLocked: true` and incremented `version`. |
| `PUT /api/admin/users/{username}/unlock` | `{ "version": 2 }` | `200`: account with `isLocked: false` and incremented `version`. |
| `DELETE /api/admin/users/{username}?version=1` | Current version | `204`: account disabled and removed from lists. |

User response fields: `username`, `displayName`, `role`, `isLocked`, `version`, `createdAtUtc`, `updatedAtUtc`. Locked accounts remain visible in list/detail responses but cannot log in or use existing tokens. Unlocking requires a new login; old tokens remain revoked. Passwords must have 8–128 characters and are PBKDF2-hashed before storage. A username cannot be reused after deletion, preserving identity in request history. Update/delete/lock/unlock return `409` for a stale version. The current Admin cannot delete or lock itself; the last unlocked, active Administrator cannot be demoted, deleted or locked. Any update, deletion, lock or unlock increments the account version and invalidates existing tokens. Common errors: `400` invalid fields, `401` missing/invalid token, `403` non-Admin, `404` unknown/deleted user, `409` duplicate username or state conflict.

### `GET /health`

Endpoint kiểm tra tiến trình API, công khai; response `200`: `{"status":"ok"}`. Chưa kiểm tra kết nối database.

## Đề xuất và duyệt nhu cầu — đã triển khai

Tên trạng thái tham chiếu `workflow-draft.md`. Mỗi đề xuất có `reason` và ít nhất một dòng hàng khi gửi. `productName` là tên hàng; không có giá dự kiến.

**Danh mục sản phẩm.** Mỗi đề xuất thuộc đúng một danh mục (`categoryCode`), chọn khi tạo và đổi được khi còn `Draft`/`Returned`. `GET /api/catalog/categories` (mọi tài khoản đã đăng nhập) trả các danh mục theo thứ tự hiển thị, mỗi danh mục có `code`, `name`, `isOther` và `items` (`id`, `name`) là mặt hàng có sẵn: `STATIONERY`, `FURNITURE`, `COMPUTER`, `PRINTING`, `PANTRY`, `EQUIPMENT` và `OTHER` (không có mặt hàng có sẵn). Dòng hàng gửi `catalogItemId` để chọn mặt hàng có sẵn, khi đó tên lấy theo danh mục và mặt hàng phải thuộc danh mục của đề xuất (sai thì `400`). Không gửi `catalogItemId` nghĩa là hàng Other: `productName` bắt buộc, đề xuất vẫn giữ danh mục của nó. Đổi danh mục kèm mặt hàng dùng `PUT /api/requests/{id}/category` với `{"categoryCode":"COMPUTER","lines":[{"catalogItemId":20,"quantity":2},{"productName":"Laptop stand","quantity":1}],"version":5}`: danh mục và toàn bộ dòng hàng (thay thế các dòng cũ) được lưu trong một giao dịch, lỗi ở bất kỳ bước nào (dòng không hợp lệ `400`, phiên bản cũ `409`, lỗi khi ghi) thì danh mục và mặt hàng cũ giữ nguyên; lịch sử ghi `CategoryChanged` (gửi cùng danh mục hiện tại thì ghi `LinesReplaced`). **Dòng trùng mặt hàng được gộp:** thêm, sửa dòng hoặc thay toàn bộ dòng mà ra hai dòng cùng mặt hàng thì backend giữ một dòng và cộng số lượng (dòng đã có được giữ, dòng mới hoặc dòng vừa sửa được cộng vào rồi bỏ đi). Mặt hàng có sẵn so theo `catalogItemId`; hàng Other chỉ so với hàng Other, theo tên đã bỏ khoảng trắng thừa và không phân biệt hoa/thường; tên Other được lưu sau khi bỏ khoảng trắng thừa. Tổng vượt giới hạn `int` trả `400`. `PATCH /api/requests/{id}` với `categoryCode` khác vẫn bị `409` nếu còn mặt hàng có sẵn của danh mục cũ; gửi duyệt bị `409` nếu chưa có danh mục (đề xuất tạo trước khi có danh mục). Dữ liệu danh mục, mặt hàng và nhà cung cấp mẫu được seed trong migration `ProductCategories`, migration `MoreSampleSuppliers` bổ sung để mỗi danh mục có 5 nhà cung cấp mẫu (35 nhà); nhà cung cấp có sẵn trước migration `ProductCategories` được xếp vào `OTHER`. Màn **Suppliers** của Procurement Officer đọc `GET /api/suppliers` (không lọc) và nhóm theo danh mục, hiện chỉ để xem. Dữ liệu lưu bằng EF Core/PostgreSQL; SQLite chỉ dùng khi phát triển/kiểm thử.

Ví dụ `RequestDetail` dùng làm response cho tạo/xem/sửa/gửi/duyệt:

```json
{
  "id": "b75e6bf5-e8f4-4cbe-ac44-8debc631aef9",
  "requesterId": "requester",
  "reason": "Bổ sung vật tư làm việc tháng 12",
  "categoryCode": "STATIONERY",
  "categoryName": "Stationery",
  "status": "Draft",
  "version": 1,
  "lines": [
    {"id":"f851e0da-0bc6-4ea9-b7a4-a1787bf46e67","productName":"A4 paper","catalogItemId":1,"quantity":5}
  ],
  "createdAtUtc": "2026-12-08T08:00:00Z",
  "updatedAtUtc": "2026-12-08T08:00:00Z"
}
```

`id` và các mốc giờ do server tạo; `quantity` là số nguyên dương. `version` đang được dùng để phát hiện sửa đồng thời. Các endpoint cần đăng nhập trả `401` khi thiếu/token không hợp lệ; thao tác trái quyền trả `403`; tài nguyên thiếu hoặc bị ẩn khi đọc trả `404`; trạng thái hoặc phiên bản không phù hợp trả `409`; JSON/truy vấn/giá trị đầu vào sai trả `400`. Quyền xem cuối cùng vẫn cần nhóm xác nhận.

| Phương thức/đường dẫn | Quyền hiện tại | Request | Response thành công | Trạng thái trước → sau |
| --- | --- | --- | --- | --- |
| `GET /api/requests?page=1&pageSize=20&status=Draft` | Người lập thấy của mình; Approver thấy các đề xuất không còn là nháp; Procurement thấy từ `NeedApproved`; Finance thấy từ `QuotationSubmitted`, kể cả `QuotationReturned`; Procurement/Finance vẫn thấy `Rejected` nếu Finance từ chối báo giá | Query; không có body | `200` danh sách `items` tóm tắt, `page`, `pageSize`, `totalCount` | Không đổi |
| `POST /api/requests` | Requester, Approver, Procurement, Finance | `{"reason":"Bổ sung vật tư làm việc tháng 12","categoryCode":"STATIONERY"}` | `201` `RequestDetail`, header `Location` | Tạo `Draft` |
| `GET /api/requests/{id}` | Người lập; Approver nếu không còn là nháp; Procurement từ `NeedApproved`; Finance từ `QuotationSubmitted`, kể cả `QuotationReturned`; Procurement/Finance vẫn thấy `Rejected` nếu Finance từ chối báo giá | Không có body | `200` `RequestDetail` | Không đổi |
| `PATCH /api/requests/{id}` | Chủ đề xuất | `{"reason":"Lý do đã sửa","categoryCode":"STATIONERY","version":1}` (`categoryCode` không gửi thì giữ nguyên) | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `DELETE /api/requests/{id}?version=1` | Chủ đề xuất | `version` trong query; không có body | `204` | Chỉ ẩn `Draft`, giữ lịch sử trong DB |
| `PUT /api/requests/{id}/category` | Chủ đề xuất | `{"categoryCode":"COMPUTER","lines":[{"catalogItemId":20,"quantity":2}],"version":5}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên; đổi danh mục và thay mọi dòng trong một giao dịch |
| `POST /api/requests/{id}/lines` | Chủ đề xuất | `{"catalogItemId":1,"quantity":5,"version":1}` hoặc hàng Other `{"productName":"Laptop stand","quantity":1,"version":1}` | `201` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `PATCH /api/requests/{id}/lines/{lineId}` | Chủ đề xuất | `{"catalogItemId":1,"quantity":6,"version":2}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `DELETE /api/requests/{id}/lines/{lineId}?version=3` | Chủ đề xuất | `version` trong query; không có body | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `POST /api/requests/{id}/submit` | Chủ đề xuất | `{"version":4}` | `200` `RequestDetail` | `Draft`/`Returned` → `Submitted` |
| `POST /api/requests/{id}/approve-need` | Approver khác người lập | `{"version":5}` | `200` `RequestDetail` | `Submitted` → `NeedApproved` |
| `POST /api/requests/{id}/return` | Approver khác người lập | `{"reason":"Cần điều chỉnh số lượng","version":5}` | `200` `RequestDetail` | `Submitted` → `Returned` |
| `POST /api/requests/{id}/reject` | Approver khác người lập | `{"reason":"Không cần mua","version":5}` | `200` `RequestDetail` | `Submitted` → `Rejected` |
| `GET /api/requests/{id}/history` | Cùng quyền xem chi tiết đề xuất | Không có body | `200` mảng `HistoryEvent` | Không đổi |

Ví dụ `HistoryEvent`: `{"action":"Returned","fromStatus":"Submitted","toStatus":"Returned","actorId":"approver","reason":"Cần điều chỉnh số lượng","atUtc":"2026-12-08T09:00:00Z","version":2,"snapshotJson":"{...}"}`. `snapshotJson` là chuỗi JSON mô tả đề xuất sau hành động; lịch sử lưu cả việc sửa rồi gửi lại.

**Các lựa chọn tạm cần nhóm xác nhận:** mọi người mang vai trò Approver có thể duyệt đề xuất không phải của mình; Approver lập đề xuất sẽ chưa có người duyệt thay thế trong bộ tài khoản demo; `RequesterId`/`ActorId` dùng username từ JWT; quyền xem cuối cùng cần Trang và Kiên rà soát. `reason` ở cấp đề xuất, `version` trong JSON/query và xóa mềm bản nháp là hành vi backend hiện tại. Dashboard/xuất báo cáo thuộc DB-04 và chưa có endpoint trong checkout này.

## Issue #4 — suppliers, quotations, and quotation approval

Procurement may read requests from `NeedApproved` through `Closed`, including `QuotationReturned` and `QuotationSubmitted`. Finance sees a request only after Procurement explicitly submits its quotations (`QuotationSubmitted`). After Finance returns the quotations (`QuotationReturned`), Finance keeps read-only access to the request, quotations and history so it can follow up; only Procurement can change and resubmit them. After Finance rejects quotations, Procurement and Finance retain read access to the `Rejected` request, quotations, and history so they can see the rejection reason. A need rejected by Approver remains hidden from both roles. Requester access remains restricted to their own requests.

- `GET /api/suppliers?category=COMPUTER`: authenticated supplier list; the optional `category` filter returns only suppliers of that product category (unknown category returns `400`).
- `POST /api/suppliers`: Procurement Officer creates a supplier. Body: `{ "code": "S1", "name": "Supplier One", "contactEmail": null, "categoryCode": "STATIONERY" }`. Each supplier belongs to exactly one category; `categoryCode` is required.
- `GET /api/requests/{requestId}/quotations`: lists quotations with calculated totals. Uses the same request-visibility rule as `GET /api/requests/{id}`; an inaccessible request returns `404`.
- `POST /api/requests/{requestId}/quotations`: Procurement Officer adds one quotation while the request is `NeedApproved` or `QuotationReturned`. Body: `{ "supplierId": "<guid>", "currency": "VND", "validUntil": "2026-12-31", "leadTimeDays": 2, "shippingFee": 10000, "taxRate": 8, "lines": [{ "requestLineId": "<guid>", "unitPrice": 50000 }], "version": 3 }`. Each quotation must price every request line exactly once. The supplier must belong to the request's category, otherwise `400` (requests created before categories accept any supplier); XML import applies the same check. One quotation per supplier; at most three per request. Adding quotations never submits them to Finance automatically.
- `DELETE /api/requests/{requestId}/quotations/{quoteId}?version=3`: Procurement Officer removes a quotation in `NeedApproved` or `QuotationReturned`; invalidates the prior finance confirmation.
- `GET /api/requests/{requestId}/quotations/compare`: same visibility rule; calculated `subtotal`, `taxAmount`, `shippingFee`, `grandTotal`, and `leadTimeDays`; ordered by lowest grand total, then shortest delivery time, then quotation ID.
- `PUT /api/config/budgets/{yyyyMM}`: Administrator configures available monthly budget; body `{ "amount": 1000000 }`.
- `GET /api/config/budgets/current`: Finance Officer or Administrator reads the current UTC month's remaining budget (`monthKey`, `availableAmount`); `404` if not configured.
- `POST /api/requests/{requestId}/quotations/{quoteId}/financial-check`: Finance Officer confirms the configured current-month budget for the selected quotation only in `QuotationSubmitted`; body `{ "version": 3 }`. Insufficient budget returns HTTP 200 with status `QuotationReturned`, a reason, and an audit entry. No Approver monetary limit is required.
- `POST /api/requests/{requestId}/quotations/{quoteId}/approve`: Finance Officer selects one quotation from a `QuotationSubmitted` request; body `{ "version": 4 }`. Requires two or three valid, unexpired quotations and finance confirmation. Atomically deducts the selected quotation's `grandTotal` from the current UTC month's available budget, moves the request to `QuoteApproved`, and records the decision. Response includes `remainingBudget`. If another approval has consumed the balance, returns `409` without approving or deducting. The Approver who approved the need has no quotation approval permission.

All mutating endpoints require authentication and return a problem response for invalid input or business conflicts. The current implementation assumes VND only because currency conversion is not yet defined. The monthly budget amount is the remaining amount: Finance confirmation does not reserve it; quotation approval deducts it once. No cancellation or refund workflow exists yet; broader DB-02 reconciliation remains a team decision. XML import/export and XSD validation belong to QA-03 (#19), not this JSON API.

## Issue #5 — quotation decisions, purchase order, receipts, and closure

The request-level status now distinguishes `Returned` (need review, requester revises), `NeedApproved` (Procurement prepares quotations), `QuotationSubmitted` (Finance review), and `QuotationReturned` (Procurement revises quotations). The other downstream states are `Ordered`, `PartiallyReceived`, `Received`, and `Closed`. `Rejected` is terminal.

| Method/path | Role | Input | Effect |
| --- | --- | --- | --- |
| `POST /api/requests/{id}/quotations/return` | Finance | `{ "reason": "...", "version": 5 }` | `QuotationSubmitted` → `QuotationReturned`; clears Finance confirmation |
| `POST /api/requests/{id}/quotations/reject` | Finance | Same | `QuotationSubmitted` → `Rejected`; clears Finance confirmation |
| `POST /api/requests/{id}/quotations/submit` | Procurement | `{ "version": 6 }` | `NeedApproved`/`QuotationReturned` → `QuotationSubmitted` after 2–3 valid, nonexpired quotations; locks quotation edits and records submitter, time, and quote IDs in history |
| `POST /api/requests/{id}/order` | Procurement | `{ "version": 7 }` | Creates one immutable PO snapshot from selected quotation; `QuoteApproved` → `Ordered`; returns 201 |
| `GET /api/requests/{id}/order` | Request owner, Approver, Procurement, Finance | None | Returns PO lines, received/remaining quantities, batches, handover, and transfer |
| `POST /api/requests/{id}/order/receipts` | Finance | `{ "lines": [{ "purchaseOrderLineId": "<guid>", "quantity": 2 }], "version": 8 }` | Adds one batch; `Ordered`/`PartiallyReceived` → `PartiallyReceived` or `Received` |
| `POST /api/requests/{id}/order/handover` | Finance | `{ "note": "...", "version": 9 }` | Stores Finance signature after full receipt |
| `POST /api/requests/{id}/order/document-transfer` | Finance | Same | Records in-system document transfer after signature |
| `POST /api/requests/{id}/order/close` | Finance | `{ "version": 11 }` | `Received` → `Closed` only after full receipt, signature, and transfer |

All updates append request history and check the request version. An unexpected order line, duplicate receipt line, nonpositive or excess quantity, duplicate PO, or early closure is rejected. The PO stores supplier and line names/prices at creation. No payment or inventory process is introduced.

**Integration note:** The budget configuration from issue #4 is still temporary and needs reconciliation with Kiên's DB-02 model before production deployment. The user confirmed on 13/12 that Finance performs receipt recording, handover signing, document transfer, and closure for this implementation.

## BE-05: Interactive API documentation and list queries

In Development, open `/swagger` for the interactive UI or `/openapi/v1.json` for the OpenAPI document. Login with `POST /api/auth/login`, copy only the `accessToken` value, and paste it into Swagger's **Authorize** dialog. The document marks protected operations with the Bearer scheme; login and health remain public. Outside Development, both documentation endpoints are disabled unless `ApiDocs__Enabled=true` is set for a controlled demo environment. Do not publish demo credentials or tokens in documentation.

`GET /api/requests` supports:

| Query | Meaning | Default / constraint |
| --- | --- | --- |
| `page`, `pageSize` | One-based pagination | `1`, `20`; `pageSize` 1–100 |
| `status` | Request status, case-insensitive | Optional; invalid value returns 400 |
| `search` | Case-insensitive match in purchase reason or item name | Optional, at most 100 characters |
| `sortBy` | `createdAtUtc`, `updatedAtUtc`, `reason`, `status` | `createdAtUtc` |
| `sortDirection` | `asc` or `desc` | `desc` |

The response remains `{ items, page, pageSize, totalCount }`. Visibility filters apply before searching and counting; ties are ordered by request ID so pages are deterministic. Example: `/api/requests?status=Submitted&search=paper&sortBy=reason&sortDirection=asc&page=1&pageSize=20`.

Ví dụ response `200` của danh sách đề xuất (mỗi `items[]` là `RequestSummary`, không chứa dòng hàng):

```json
{
  "items": [{"id":"b75e6bf5-e8f4-4cbe-ac44-8debc631aef9","requesterId":"requester","reason":"Office paper","categoryCode":"STATIONERY","categoryName":"Stationery","status":"Submitted","version":3,"createdAtUtc":"2026-12-13T08:00:00Z","updatedAtUtc":"2026-12-13T08:05:00Z"}],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1
}
```

`GET /api/suppliers?search=paper` supports optional case-insensitive search by code or name, limited to 100 characters. It still returns the existing array shape, ordered by name then ID. A request has at most three quotations and one PO, so those request-scoped resources do not need list pagination.

Successful response shapes for the remaining steps:

| Endpoint group | Success shape |
| --- | --- |
| `GET /api/suppliers`, `POST /api/suppliers` | Array of `{ id, name, code, contactEmail, categoryCode }` (`200`), or one created supplier (`201` + `Location`) |
| `GET /api/requests/{id}/quotations`, `GET /api/requests/{id}/quotations/compare` | Quotation summaries with `id`, `supplierId`, `supplierName`, `validUntil`, `leadTimeDays`, `subtotal`, `taxAmount`, `shippingFee`, `grandTotal`, `isSelected`, `note`; comparison wraps the array in `{ requestId, status, version, quotations }` |
| `POST /api/requests/{id}/quotations` | `201` `{ id, version }` plus `Location`; `DELETE` returns `200` `{ version }` |
| Quotation decisions and approval | `200` with request `id`, `status`, `version`; approval also returns `selectedQuotationId`. Finance confirmation returns `{ version, quoteId, amount }`, or `{ id, status, version, reason }` when it moves to `QuotationReturned` |
| `GET/POST /api/requests/{id}/order` and receipt/handover/transfer/close | Order detail: PO IDs, supplier, totals, `status`, `version`, `lines` (ordered, received and remaining quantities), `receipts`, `handover`, `documentTransfer`. Creation returns `201` + `Location`; other successful operations return `200` |

All request and quotation mutations that take `version` require the current request version; clients should reload after a `409`. List responses are filtered by the authenticated user's visibility before `totalCount` is computed.

## Error responses

API failures use `application/problem+json` with `status`, `title`, and `traceId`. The OpenAPI document includes success codes (`200`, `201`, `204` as applicable), response media types, and applicable error codes for each endpoint. `204` has no body.

| HTTP code | Meaning | Example |
| --- | --- | --- |
| `400` | Invalid input, malformed JSON, invalid path/query value | `page=abc`, `pageSize=101`, nonpositive line quantity |
| `401` | Missing/invalid Bearer token, or invalid login credentials | `GET /api/auth/me` without a token |
| `403` | Authenticated user lacks a role or ownership needed for the action | Requester tries to create a PO |
| `404` | Missing resource or a request hidden from that reader | Approver reads another person's draft; body is Problem Details |
| `409` | State, version, duplicate or quantity conflict | Second PO for one request; receipt exceeds approved quantity |

Error titles returned by the backend are in English. Clients should use HTTP status and `title`, without parsing a particular sentence. Invalid typed query values such as `page=abc` now return `400` instead of `500`; malformed JSON also returns `400`. Unexpected server errors use the exception handler; no exception details are included in ordinary responses. `GET /health` is not a database readiness check.

## Quotation XML Import & Export (`QA-03` — Implemented)

- **Schema:** `xml-samples/quotation.xsd` (`urn:ssi03:quotation:v1`, XSD 1.0).
- **Security & Atomicity:** XML is parsed with `DtdProcessing.Prohibit` and `XmlResolver = null` (XXE protection, 1 MB body limit) and validated against XSD **before** querying or modifying the database. Any XSD, arithmetic, or business validation error returns `application/problem+json` (`400`/`409`) with `errors` details and writes nothing to the database.

| Method & Path | Role | Request | Success Response | Errors |
| --- | --- | --- | --- | --- |
| `POST /api/requests/{requestId}/quotations/import-xml?version={int}` | `ProcurementOfficer` | Raw XML body (`application/xml` or `text/xml`) matching `quotation.xsd` | `201 Created` `{"id","supplierId","supplierCode","version"}` + `Location` | `400` (XSD/XXE/math/line mismatch/unknown supplier), `401`, `403`, `404`, `409` (state/version/max 3 quotes/duplicate supplier) |
| `GET /api/requests/{requestId}/quotations/{quoteId}/export-xml` | Same request visibility rule as `GET /api/requests/{id}`; Finance only after `QuotationSubmitted` | None | `200 OK` (`application/xml; charset=utf-8`), attachment `quotation-{id}.xml` valid against `quotation.xsd` | `401`, `404` |
