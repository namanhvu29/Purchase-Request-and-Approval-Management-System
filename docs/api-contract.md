# Hợp đồng API — bản đầu cho issue #1

**Trạng thái:** Nam Anh soạn bản đầu ngày 08/12/2026. Trang và Kiên cần rà soát trước khi dùng làm hợp đồng chung cho màn hình và database. Phần đăng nhập bên dưới đã có mã chạy; các endpoint đề xuất ở cuối file chưa tồn tại.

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

## Bản đề xuất hợp đồng cho đề xuất và duyệt nhu cầu — chưa triển khai

Trang và Kiên cần rà soát JSON và khả năng lưu trữ trước khi Nam Anh viết API nghiệp vụ. Tên trạng thái tham chiếu `workflow-draft.md`. Mỗi đề xuất có `reason` và ít nhất một dòng hàng khi gửi. `productName` là tên hàng văn phòng phẩm nhập bởi nhân viên; không có giá dự kiến.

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
| `GET /api/requests?page=1&pageSize=20&status=Draft` | Người đăng nhập, lọc theo quyền xem cần chốt | Query; không có body | `200` danh sách `items` tóm tắt, `page`, `pageSize`, `totalCount` | Không đổi |
| `POST /api/requests` | Nhân viên lập đề xuất | `{"reason":"Bổ sung vật tư làm việc tháng 12"}` | `201` `RequestDetail`, header `Location` | Tạo `Draft` |
| `GET /api/requests/{id}` | Quyền xem cần chốt | Không có body | `200` `RequestDetail` | Không đổi |
| `PATCH /api/requests/{id}` | Chủ đề xuất | `{"reason":"Lý do đã sửa","version":1}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `DELETE /api/requests/{id}` | Chủ đề xuất | Không có body | `204` | Chỉ xóa `Draft` |
| `POST /api/requests/{id}/lines` | Chủ đề xuất | `{"productName":"Giấy A4","quantity":5,"version":1}` | `201` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `PATCH /api/requests/{id}/lines/{lineId}` | Chủ đề xuất | `{"productName":"Giấy A4","quantity":6,"version":2}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `DELETE /api/requests/{id}/lines/{lineId}` | Chủ đề xuất | `{"version":3}` | `200` `RequestDetail` | `Draft`/`Returned` → giữ nguyên |
| `POST /api/requests/{id}/submit` | Chủ đề xuất | `{"version":4}` | `200` `RequestDetail` | `Draft`/`Returned` → `Submitted` |
| `POST /api/requests/{id}/approve-need` | Approver được phân công, không tự duyệt | `{"version":5}` | `200` `RequestDetail` | `Submitted` → `NeedApproved` |
| `POST /api/requests/{id}/return` | Approver được phân công, không tự duyệt | `{"reason":"Cần điều chỉnh số lượng","version":5}` | `200` `RequestDetail` | `Submitted` → `Returned` |
| `POST /api/requests/{id}/reject` | Approver được phân công, không tự duyệt | `{"reason":"Không cần mua","version":5}` | `200` `RequestDetail` | `Submitted` → `Rejected` |
| `GET /api/requests/{id}/history` | Quyền xem cần chốt | Không có body | `200` mảng `HistoryEvent` | Không đổi |

Ví dụ `HistoryEvent`: `{"fromStatus":"Submitted","toStatus":"Returned","actorId":"approver","reason":"Cần điều chỉnh số lượng","atUtc":"2026-12-08T09:00:00Z","version":2}`. Lịch sử cần lưu cả việc sửa rồi gửi lại; schema lưu phiên bản chi tiết sẽ phối hợp Kiên thiết kế.

**Điểm cần xác nhận trước khi triển khai:** quyền xem và người duyệt được phân công; cách gắn vai trò Requester cho nhân viên đang mang vai trò khác; tách `reason` ở cấp đề xuất hay dòng hàng; cơ chế `version`/HTTP `ETag`; xóa bản nháp vật lý hay mềm; tên trạng thái; cấu trúc lỗi `409`. Sau bước này là nhà cung cấp/báo giá → ngân sách/xác nhận → PO → biên nhận/bàn giao → dashboard/xuất báo cáo. Không coi các endpoint trong phần này là API đã tồn tại.
