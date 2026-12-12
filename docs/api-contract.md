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
