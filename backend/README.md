# Backend SSI-03

ASP.NET Core 10 Web API nằm trong `PurchaseRequests.Api/`. API có đăng nhập JWT Bearer, năm chính sách vai trò, đề xuất/dòng hàng/duyệt nhu cầu, báo giá, PO, nhận hàng nhiều đợt, lịch sử, health và Swagger/OpenAPI. API báo cáo do DB-04 phụ trách chưa triển khai tại đây.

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
export Database__Provider=Sqlite
export ConnectionStrings__PurchaseRequests='Data Source=ssi03-dev.db'
dotnet run --project backend/PurchaseRequests.Api --no-launch-profile
```

Trong môi trường Development, nếu không có `Auth:Users`, API tạo năm tài khoản demo từ `Auth__DemoPassword`: `requester`, `approver`, `procurementofficer`, `financeofficer`, `administrator`. Mỗi tài khoản có vai trò tương ứng. `Database__Provider=Sqlite` chỉ dành cho phát triển/kiểm thử cục bộ; database được tạo khi khởi động. Không commit mật khẩu hoặc signing key.

```bash
curl -sS -X POST http://localhost:5080/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"username":"requester","password":"<mật khẩu demo>"}'
```

`GET /swagger` mở giao diện thử API và `GET /openapi/v1.json` trả đặc tả. Cả hai mặc định chỉ mở trong Development; đặt `ApiDocs__Enabled=true` để bật có chủ đích ở môi trường demo. Trong Swagger, gọi login rồi dán giá trị `accessToken` vào nút **Authorize** để thử các endpoint cần đăng nhập. `GET /health` kiểm tra API còn chạy, chưa kiểm tra database. Hợp đồng chi tiết: `../docs/api-contract.md`.

## PostgreSQL và migration

Ngoài Development, API bắt buộc cấu hình `ConnectionStrings__PurchaseRequests` bằng connection string PostgreSQL và cần áp dụng migration trước khi gọi các endpoint đề xuất. Migration `InitialRequests` tạo ba bảng `purchase_requests`, `request_lines`, `request_history`. Không tự chạy migration trên mỗi lần khởi động API.

```bash
dotnet tool install --global dotnet-ef --version 10.0.15
export ConnectionStrings__PurchaseRequests='Host=...;Database=...;Username=...;Password=...'
dotnet ef database update --project backend/PurchaseRequests.Api --context RequestDbContext
```

Giữ connection string trong biến môi trường hoặc secret manager, không commit vào Git. API hiện dùng tên đăng nhập trong JWT làm `RequesterId`/`ActorId`; Kiên cần đối chiếu điểm này với thiết kế bảng `User` trước khi tích hợp migration chung. SQLite cục bộ dùng `EnsureCreated`, còn migration ở trên dành cho PostgreSQL.

Để chạy kiểm thử:

```bash
dotnet test tests/PurchaseRequests.Tests/PurchaseRequests.Tests.csproj
```

## Cấu hình tài khoản ngoài Development

API yêu cầu `Auth__Issuer`, `Auth__Audience`, `Auth__SigningKey` (ít nhất 32 byte) và tài khoản hợp lệ cho đủ năm vai trò. Khai báo mỗi tài khoản qua `Auth__Users__0__Username`, `Auth__Users__0__DisplayName`, `Auth__Users__0__Role`, `Auth__Users__0__PasswordHash`, rồi tăng chỉ số cho các tài khoản tiếp theo. Ví dụ tạo hash từ stdin:

```bash
read -rs -p 'Mật khẩu: ' SSI03_PASSWORD; echo
printf '%s\n' "$SSI03_PASSWORD" | dotnet run --project backend/PurchaseRequests.Api -- hash-password
unset SSI03_PASSWORD
```

Không dùng `Auth__DemoPassword` ngoài Development. Nếu thiếu cấu hình bảo mật hoặc tài khoản, API từ chối khởi động. Nơi lưu và quản lý tài khoản lâu dài cần thống nhất với Kiên khi thiết kế database. Để frontend gọi API từ một origin khác, cấu hình `Cors__AllowedOrigins__0` bằng origin chính xác, ví dụ `https://example.pages.dev`.

## Issue #4 quotation API

Supplier, quotation, comparison, financial-check, and quotation-approval endpoints are documented in `../docs/api-contract.md`. Migration `SupplierQuotations` adds their tables. In local SQLite development, `EnsureCreated` creates the schema on a fresh database; an existing local database created before this change must be recreated or migrated separately. In PostgreSQL, apply EF migrations before using these endpoints.

An Administrator must configure the current month's available budget and each Approver's limit. Finance then confirms a specific quotation; the same Approver who approved the need may approve that quotation only when two or three valid quotations exist. DB-02 integration with Kiên is still needed for the final budget model, reservation, and refund behavior. XML import/export and XSD validation are covered by QA-03.

## Issue #5 order and receiving flow

After quotation approval, Procurement creates one PO from the selected quotation. Finance records one or more receipt batches, signs handover after full receipt, records document transfer, and closes the request. These endpoints and JSON bodies are listed in `../docs/api-contract.md`. Apply the `OrdersAndReceiving` migration to PostgreSQL; a fresh SQLite development database is needed when using `EnsureCreated`.

Quotation return now uses `QuotationReturned` and goes back to Procurement for resubmission. Quotation rejection is terminal. The temporary budget model from issue #4 still needs reconciliation with Kiên's DB-02 work.
