# Backend SSI-03

ASP.NET Core 10 Web API cho issue #1 nằm trong `PurchaseRequests.Api/`. Hiện có đăng nhập, JWT Bearer, năm chính sách vai trò, endpoint kiểm tra quyền Administrator, health và OpenAPI JSON. Các API đề xuất/duyệt/PO chưa triển khai.

## Chạy tại máy cá nhân

Cần .NET SDK 10. Từ thư mục gốc repo:

```bash
export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS=http://localhost:5080
export Auth__Issuer=ssi03-api
export Auth__Audience=ssi03-web
export Auth__SigningKey="$(openssl rand -hex 32)"
read -rs -p 'Mật khẩu demo: ' Auth__DemoPassword; echo
export Auth__DemoPassword
dotnet run --project backend/PurchaseRequests.Api --no-launch-profile
```

Trong môi trường Development, nếu không có `Auth:Users`, API tạo năm tài khoản demo từ `Auth__DemoPassword`: `requester`, `approver`, `procurementofficer`, `financeofficer`, `administrator`. Mỗi tài khoản có vai trò tương ứng; chỉ dùng cơ chế này để phát triển tại máy cá nhân. Không commit mật khẩu hoặc signing key.

```bash
curl -sS -X POST http://localhost:5080/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"username":"requester","password":"<mật khẩu demo>"}'
```

`GET /openapi/v1.json` chỉ mở trong Development. `GET /health` kiểm tra API còn chạy, chưa kiểm tra database. Hợp đồng chi tiết: `../docs/api-contract.md`.

## Cấu hình tài khoản ngoài Development

API yêu cầu `Auth__Issuer`, `Auth__Audience`, `Auth__SigningKey` (ít nhất 32 byte) và tài khoản hợp lệ cho đủ năm vai trò. Khai báo mỗi tài khoản qua `Auth__Users__0__Username`, `Auth__Users__0__DisplayName`, `Auth__Users__0__Role`, `Auth__Users__0__PasswordHash`, rồi tăng chỉ số cho các tài khoản tiếp theo. Ví dụ tạo hash từ stdin:

```bash
read -rs -p 'Mật khẩu: ' SSI03_PASSWORD; echo
printf '%s\n' "$SSI03_PASSWORD" | dotnet run --project backend/PurchaseRequests.Api -- hash-password
unset SSI03_PASSWORD
```

Không dùng `Auth__DemoPassword` ngoài Development. Nếu thiếu cấu hình bảo mật hoặc tài khoản, API từ chối khởi động. Nơi lưu và quản lý tài khoản lâu dài cần thống nhất với Kiên khi thiết kế database. Để frontend gọi API từ một origin khác, cấu hình `Cors__AllowedOrigins__0` bằng origin chính xác, ví dụ `https://example.pages.dev`.
