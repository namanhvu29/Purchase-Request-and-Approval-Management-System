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

## Endpoint dự kiến cho luồng tiếp theo — chưa triển khai

Nam Anh sẽ thống nhất với Trang và Kiên trước khi mã hóa. Đề xuất phạm vi đầu tiên:

| Mục đích | Đường dẫn đề xuất | Vai trò dự kiến | Chuyển trạng thái dự kiến |
| --- | --- | --- | --- |
| Danh sách/tạo đề xuất | `GET/POST /api/requests` | Requester | tạo `Draft` |
| Xem/sửa/xóa bản nháp | `GET/PATCH/DELETE /api/requests/{id}` | quyền xem cần chốt; sửa/xóa chỉ chủ đề xuất | `Draft` giữ nguyên hoặc bị xóa |
| Gửi/gửi lại | `POST /api/requests/{id}/submit` | chủ đề xuất | `Draft`/`Returned` → `Submitted` |
| Duyệt nhu cầu | `POST /api/requests/{id}/approve-need` | Approver, không tự duyệt | `Submitted` → `NeedApproved` |
| Trả lại/từ chối | `POST /api/requests/{id}/return`, `POST /api/requests/{id}/reject` | Approver, không tự duyệt | `Submitted` → `Returned`/`Rejected` |
| Xem lịch sử | `GET /api/requests/{id}/history` | người có quyền xem đề xuất | không đổi |

Request/response, mã lỗi nghiệp vụ, quyền xem chi tiết và tên trạng thái của các endpoint dự kiến này **chưa chốt**. Không coi bảng là API đã tồn tại. Sau bước đề xuất là nhà cung cấp/báo giá → ngân sách/xác nhận → PO → biên nhận/bàn giao → dashboard/xuất báo cáo.
