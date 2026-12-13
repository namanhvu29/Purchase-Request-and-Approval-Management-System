# Hợp đồng API — bản đầu cho issue #1

**Trạng thái:** Nam Anh cập nhật ngày 11/12/2026. Endpoint đăng nhập và các endpoint đề xuất/duyệt nhu cầu bên dưới đã có mã chạy. Trang và Kiên cần rà soát schema, quyền xem và định danh người dùng trước khi coi đây là hợp đồng chung cuối cùng.

## Quy ước đang triển khai

- Base path: `/api`. JSON dùng `camelCase`, UTF-8.
- API trả `application/problem+json` cho lỗi. Endpoint cần đăng nhập nhận header `Authorization: Bearer <accessToken>`.
- `401` nghĩa là chưa đăng nhập hoặc token không hợp lệ; `403` nghĩa là đã đăng nhập nhưng sai vai trò. Không dùng HTTP 200 cho lỗi nghiệp vụ.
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

### `GET /health`

Endpoint kiểm tra tiến trình API, công khai; response `200`: `{"status":"ok"}`. Chưa kiểm tra kết nối database.

## Đề xuất và duyệt nhu cầu — đã triển khai

Tên trạng thái tham chiếu `workflow-draft.md`. Mỗi đề xuất có `reason` và ít nhất một dòng hàng khi gửi. `productName` là tên hàng văn phòng phẩm nhập bởi nhân viên; không có giá dự kiến. Dữ liệu lưu bằng EF Core/PostgreSQL; SQLite chỉ dùng khi phát triển/kiểm thử.

Ví dụ `RequestDetail` dùng làm response cho tạo/xem/sửa/gửi/duyệt:

```json
{
  "id": "b75e6bf5-e8f4-4cbe-ac44-8debc631aef9",
  "requesterId": "requester",
  "reason": "Bổ sung vật tư làm việc tháng 12",
  "status": "Draft",
  "version": 1,
  "lines": [
    {"id":"f851e0da-0bc6-4ea9-b7a4-a1787bf46e67","productName":"Giấy A4","quantity":5}
  ],
  "createdAtUtc": "2026-12-08T08:00:00Z",
  "updatedAtUtc": "2026-12-08T08:00:00Z"
}
```

`id` và các mốc giờ do server tạo; `quantity` là số nguyên dương. `version` dự kiến dùng để phát hiện sửa đồng thời. Với mọi endpoint dưới đây, `401` nếu chưa đăng nhập, `403` nếu không có quyền, `404` nếu không tìm thấy hoặc không được phép nhìn thấy, `409` nếu trạng thái hoặc phiên bản không phù hợp. `400` nếu JSON/giá trị đầu vào không hợp lệ. Quyền xem cụ thể và cách ẩn bản ghi chưa được nhóm chốt.

| Phương thức/đường dẫn | Quyền dự kiến | Request | Response thành công | Trạng thái trước → sau |
| --- | --- | --- | --- | --- |
| `GET /api/requests?page=1&pageSize=20&status=Draft` | Chủ đề xuất thấy của mình; Approver thấy đề xuất không còn là nháp | Query; không có body | `200` danh sách `items` tóm tắt, `page`, `pageSize`, `totalCount` | Không đổi |
| `POST /api/requests` | Requester, Approver, Procurement, Finance | `{"reason":"Bổ sung vật tư làm việc tháng 12"}` | `201` `RequestDetail`, header `Location` | Tạo `Draft` |
| `GET /api/requests/{id}` | Chủ đề xuất; Approver nếu không còn là nháp | Không có body | `200` `RequestDetail` | Không đổi |
| `PATCH /api/requests/{id}` | Chủ đề xuất | `{"reason":"Lý do đã sửa","version":1}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `DELETE /api/requests/{id}?version=1` | Chủ đề xuất | `version` trong query; không có body | `204` | Chỉ ẩn `Draft`, giữ lịch sử trong DB |
| `POST /api/requests/{id}/lines` | Chủ đề xuất | `{"productName":"Giấy A4","quantity":5,"version":1}` | `201` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `PATCH /api/requests/{id}/lines/{lineId}` | Chủ đề xuất | `{"productName":"Giấy A4","quantity":6,"version":2}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `DELETE /api/requests/{id}/lines/{lineId}?version=3` | Chủ đề xuất | `version` trong query; không có body | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `POST /api/requests/{id}/submit` | Chủ đề xuất | `{"version":4}` | `200` `RequestDetail` | `Draft`/`Returned` → `Submitted` |
| `POST /api/requests/{id}/approve-need` | Approver khác người lập | `{"version":5}` | `200` `RequestDetail` | `Submitted` → `NeedApproved` |
| `POST /api/requests/{id}/return` | Approver khác người lập | `{"reason":"Cần điều chỉnh số lượng","version":5}` | `200` `RequestDetail` | `Submitted` → `Returned` |
| `POST /api/requests/{id}/reject` | Approver khác người lập | `{"reason":"Không cần mua","version":5}` | `200` `RequestDetail` | `Submitted` → `Rejected` |
| `GET /api/requests/{id}/history` | Chủ đề xuất; Approver nếu không còn là nháp | Không có body | `200` mảng `HistoryEvent` | Không đổi |

Ví dụ `HistoryEvent`: `{"action":"Returned","fromStatus":"Submitted","toStatus":"Returned","actorId":"approver","reason":"Cần điều chỉnh số lượng","atUtc":"2026-12-08T09:00:00Z","version":2,"snapshotJson":"{...}"}`. `snapshotJson` là chuỗi JSON mô tả đề xuất sau hành động; lịch sử lưu cả việc sửa rồi gửi lại.

**Các lựa chọn tạm cần nhóm xác nhận:** mọi người mang vai trò Approver có thể duyệt đề xuất không phải của mình; Approver lập đề xuất sẽ chưa có người duyệt thay thế trong bộ tài khoản demo; chỉ chủ đề xuất và Approver xem dữ liệu; `reason` ở cấp đề xuất; `version` trong JSON/query; xóa bản nháp theo kiểu ẩn; `RequesterId`/`ActorId` dùng username từ JWT. Sau bước này là nhà cung cấp/báo giá → ngân sách/xác nhận → PO → biên nhận/bàn giao → dashboard/xuất báo cáo.

## Issue #4 — suppliers, quotations, and quotation approval (implementation draft)

Procurement and Finance may read request lists, details, and history after need approval (`NeedApproved` or `QuoteApproved`) to work with the request lines. Requester access remains restricted to their own requests.

- `GET /api/suppliers`: authenticated supplier list.
- `POST /api/suppliers`: Procurement Officer creates a supplier. Body: `{ "code": "S1", "name": "Supplier One", "contactEmail": null }`.
- `GET /api/requests/{requestId}/quotations`: lists quotations with calculated totals.
- `POST /api/requests/{requestId}/quotations`: Procurement Officer adds one quotation while the request is `NeedApproved`. Body: `{ "supplierId": "<guid>", "currency": "VND", "validUntil": "2026-12-31", "leadTimeDays": 2, "shippingFee": 10000, "taxRate": 8, "lines": [{ "requestLineId": "<guid>", "unitPrice": 50000 }], "version": 3 }`. Each quotation must price every request line exactly once. One quotation per supplier; at most three per request.
- `DELETE /api/requests/{requestId}/quotations/{quoteId}?version=3`: Procurement Officer removes a quotation in `NeedApproved` or `Returned`; invalidates the prior finance confirmation.
- `GET /api/requests/{requestId}/quotations/compare`: calculated `subtotal`, `taxAmount`, `shippingFee`, `grandTotal`, and `leadTimeDays`; ordered by lowest grand total, then shortest delivery time.
- `PUT /api/config/budgets/{yyyyMM}`: Administrator configures available monthly budget; body `{ "amount": 1000000 }`.
- `PUT /api/config/approval-limits/{approverId}`: Administrator configures an Approver's monetary limit; same body.
- `POST /api/requests/{requestId}/quotations/{quoteId}/financial-check`: Finance Officer confirms configured current-month budget and the need Approver's configured limit for the selected quotation; body `{ "version": 3 }`. Insufficient budget or excess limit returns HTTP 200 with status `QuotationReturned`, a reason, and an audit entry. This temporary interface must be reconciled with Kiên's DB-02 budget model before deployment.
- `POST /api/requests/{requestId}/quotations/{quoteId}/approve`: the same Approver who approved need selects one quotation; body `{ "version": 4 }`. Requires two or three valid, unexpired quotations and finance confirmation. Moves the request to `QuoteApproved` and records the decision.

All mutating endpoints require authentication and return a problem response for invalid input or business conflicts. The current implementation assumes VND only because currency conversion is not yet defined. The monthly budget amount is an available amount; reservation, deduction, and refund rules remain a DB-02 integration decision. XML import/export and XSD validation belong to QA-03 (#19), not this JSON API.

## Issue #5 — quotation decisions, purchase order, receipts, and closure

The request-level status now distinguishes `Returned` (need review, requester revises) from `QuotationReturned` (quotation review, Procurement revises). The other downstream states are `Ordered`, `PartiallyReceived`, `Received`, and `Closed`. `Rejected` is terminal.

| Method/path | Role | Input | Effect |
| --- | --- | --- | --- |
| `POST /api/requests/{id}/quotations/return` | Same Approver who approved need | `{ "reason": "...", "version": 5 }` | `NeedApproved` → `QuotationReturned`; clears Finance confirmation |
| `POST /api/requests/{id}/quotations/reject` | Same Approver | Same | `NeedApproved` → `Rejected`; clears Finance confirmation |
| `POST /api/requests/{id}/quotations/submit` | Procurement | `{ "version": 6 }` | `QuotationReturned` → `NeedApproved` after 2–3 nonexpired quotations |
| `POST /api/requests/{id}/order` | Procurement | `{ "version": 7 }` | Creates one immutable PO snapshot from selected quotation; `QuoteApproved` → `Ordered`; returns 201 |
| `GET /api/requests/{id}/order` | Request owner, Approver, Procurement, Finance | None | Returns PO lines, received/remaining quantities, batches, handover, and transfer |
| `POST /api/requests/{id}/order/receipts` | Finance | `{ "lines": [{ "purchaseOrderLineId": "<guid>", "quantity": 2 }], "version": 8 }` | Adds one batch; `Ordered`/`PartiallyReceived` → `PartiallyReceived` or `Received` |
| `POST /api/requests/{id}/order/handover` | Finance | `{ "note": "...", "version": 9 }` | Stores Finance signature after full receipt |
| `POST /api/requests/{id}/order/document-transfer` | Finance | Same | Records in-system document transfer after signature |
| `POST /api/requests/{id}/order/close` | Finance | `{ "version": 11 }` | `Received` → `Closed` only after full receipt, signature, and transfer |

All updates append request history and check the request version. An unexpected order line, duplicate receipt line, nonpositive or excess quantity, duplicate PO, or early closure is rejected. The PO stores supplier and line names/prices at creation. No payment or inventory process is introduced.

**Integration note:** The budget configuration from issue #4 is still temporary and needs reconciliation with Kiên's DB-02 model before production deployment. The user confirmed on 13/12 that Finance performs receipt recording, handover signing, document transfer, and closure for this implementation.

## Quotation XML Import & Export (`QA-03` — Implemented)

- **Schema:** `xml-samples/quotation.xsd` (`urn:ssi03:quotation:v1`, XSD 1.0).
- **Security & Atomicity:** XML is parsed with `DtdProcessing.Prohibit` and `XmlResolver = null` (XXE protection, 1 MB body limit) and validated against XSD **before** querying or modifying the database. Any XSD, arithmetic, or business validation error returns `application/problem+json` (`400`/`409`) with `errors` details and writes nothing to the database.

| Method & Path | Role | Request | Success Response | Errors |
| --- | --- | --- | --- | --- |
| `POST /api/requests/{requestId}/quotations/import-xml?version={int}` | `ProcurementOfficer` | Raw XML body (`application/xml` or `text/xml`) matching `quotation.xsd` | `201 Created` `{"id","supplierId","supplierCode","version"}` + `Location` | `400` (XSD/XXE/math/line mismatch/unknown supplier), `401`, `403`, `404`, `409` (state/version/max 3 quotes/duplicate supplier) |
| `GET /api/requests/{requestId}/quotations/{quoteId}/export-xml` | `ProcurementOfficer`, `FinanceOfficer`, `Approver`, or request owner | None | `200 OK` (`application/xml; charset=utf-8`), attachment `quotation-{id}.xml` valid against `quotation.xsd` | `401`, `403`, `404` |
