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

`GET /swagger` mở giao diện thử API và `GET /openapi/v1.json` trả đặc tả. Cả hai mặc định chỉ mở trong Development; đặt `ApiDocs__Enabled=true` để bật có chủ đích ở môi trường demo. Trong Swagger, gọi `POST /api/auth/login`, lấy `accessToken`, chọn **Authorize** và dán token để thử các endpoint cần đăng nhập. OpenAPI liệt kê request body, tham số truy vấn, Bearer auth, dạng response, mã thành công và mã lỗi; phần JSON chi tiết và quyền theo endpoint nằm ở `../docs/api-contract.md`. `GET /health` chỉ kiểm tra tiến trình API, chưa kiểm tra database.

`GET /api/requests` hỗ trợ lọc `status`, tìm trong lý do/tên hàng bằng `search`, sắp xếp theo `createdAtUtc`/`updatedAtUtc`/`reason`/`status` với `sortDirection=asc|desc`, và `page`/`pageSize` (tối đa 100). Thứ tự phụ theo ID giúp phân trang ổn định. `GET /api/suppliers?search=...` tìm theo mã hoặc tên, trả mảng như trước. Báo giá theo từng đề xuất tối đa ba bản nên chưa phân trang; nhu cầu lọc cụ thể của màn hình Trang đang được đối chiếu tại `../docs/be05-integration-contract-review.md`.

Lỗi đầu vào, quyền, không tìm thấy và xung đột dùng `application/problem+json` với các mã `400`, `401`, `403`, `404`, `409`; tham số sai kiểu như `page=abc` trả `400`. `404` cho tài nguyên không tồn tại/không được xem cũng trả Problem Details. Chi tiết tại `../docs/api-contract.md`.

## PostgreSQL và migration

Ngoài Development, API bắt buộc cấu hình `ConnectionStrings__PurchaseRequests` bằng connection string PostgreSQL. Nhánh này có bảy migration theo thứ tự: `InitialRequests`, `SupplierQuotations`, `OrdersAndReceiving`, `ProductCategories`, `AdminUsers`, `BudgetOnlyApproval` (bỏ bảng hạn mức duyệt và cột hạn mức trong xác nhận tài chính), `AccountLocking` (thêm trạng thái khóa tài khoản). Cần chốt schema với Kiên trước khi áp dụng lên database Railway; bảng/seed `Department` chưa có trong backend hiện tại. API không tự chạy migration khi khởi động ngoài Development.

```bash
dotnet tool install --global dotnet-ef --version 10.0.15
export ConnectionStrings__PurchaseRequests='Host=...;Database=...;Username=...;Password=...'
dotnet ef database update --project backend/PurchaseRequests.Api --context RequestDbContext
```

Giữ connection string trong biến môi trường hoặc secret manager, không commit vào Git. API hiện dùng tên đăng nhập trong JWT làm `RequesterId`/`ActorId`; Kiên cần đối chiếu điểm này với thiết kế bảng `User` trước khi tích hợp migration chung. Cách hoàn ngân sách khi hủy duyệt vẫn chưa chốt với Kiên. SQLite cục bộ dùng `EnsureCreated`, còn migration ở trên dành cho PostgreSQL.

### PostgreSQL riêng cho API trên Railway

Database do nhóm khác tạo có bảng `app_users` và migration riêng, không tương thích với entity và migration của API này. Để triển khai API độc lập mà không sửa dữ liệu đó, tạo một PostgreSQL service **mới, trống** trên Railway và trỏ `ConnectionStrings__PurchaseRequests` của service API tới PostgreSQL mới. Đặt `Database__MigrateOnStartup=true` cho service API. Khi khởi động, API chỉ chạy migration nếu database trống hoặc lịch sử migration thuộc chính API; nó từ chối database có bảng/migration khác. Sau migration, API nạp các tài khoản từ `Auth__Users__N__*` nếu bảng tài khoản trống. Không dùng biến này với database PostgreSQL hiện có của nhóm. Sau lần triển khai thành công có thể bỏ `Database__MigrateOnStartup` để migration tiếp theo được thực hiện có chủ đích.

Để chạy kiểm thử:

```bash
dotnet test tests/PurchaseRequests.Tests/PurchaseRequests.Tests.csproj
```

## Cấu hình tài khoản ngoài Development

API yêu cầu `Auth__Issuer`, `Auth__Audience`, `Auth__SigningKey` (ít nhất 32 byte) và tài khoản hợp lệ cho đủ năm vai trò. Khai báo mỗi tài khoản qua `Auth__Users__0__Username`, `Auth__Users__0__DisplayName`, `Auth__Users__0__Role`, `Auth__Users__0__PasswordHash`, rồi tăng chỉ số cho các tài khoản tiếp theo. Sau migration `AdminUsers`, các tài khoản cấu hình được chép vào bảng `app_users` **một lần khi bảng trống**; những lần khởi động sau dùng dữ liệu trong bảng, nên thay đổi do Admin thực hiện không bị ghi đè. Ví dụ tạo hash từ stdin:

```bash
read -rs -p 'Mật khẩu: ' SSI03_PASSWORD; echo
printf '%s\n' "$SSI03_PASSWORD" | dotnet run --project backend/PurchaseRequests.Api -- hash-password
unset SSI03_PASSWORD
```

Không dùng `Auth__DemoPassword` ngoài Development. Nếu thiếu cấu hình bảo mật hoặc tài khoản, API từ chối khởi động. Trước khi chạy phiên bản này trên PostgreSQL, áp dụng migration `AdminUsers` để tạo `app_users`; API không tự chạy migration ngoài Development. SQLite Development đã tạo bằng code cũ cần dùng file database mới hoặc được migration riêng vì `EnsureCreated` không nâng cấp schema cũ. CORS mặc định cho phép `https://purchase-request-and-approval-management-system.pages.dev` và `http://localhost:5173`. Để cho phép domain khác, đặt Railway `ALLOWED_ORIGINS` bằng các origin chính xác, phân cách bằng dấu phẩy (hoặc dùng `Cors__AllowedOrigins__N`). Docker và ứng dụng đều bind vào `0.0.0.0:$PORT` khi Railway cấp `PORT`; không cần đặt URL HTTPS cho Kestrel vì Railway xử lý TLS ở proxy.

Admin quản lý tài khoản qua `GET/POST /api/admin/users`, `GET/PUT/DELETE /api/admin/users/{username}` và `PUT /api/admin/users/{username}/lock|unlock`. API nhận mật khẩu rõ lúc tạo/đổi mật khẩu và chỉ lưu PBKDF2 hash; response trả `isLocked` nhưng không trả mật khẩu. `PUT` cần `version` hiện tại; `DELETE` cần `?version=...`. Khóa tài khoản chặn đăng nhập và vô hiệu hóa token hiện có; mở khóa vẫn cần đăng nhập lại. Xóa là vô hiệu hóa tài khoản để giữ định danh trong lịch sử. Xem JSON và mã lỗi trong `../docs/api-contract.md`.

## Issue #4 quotation API

Supplier, quotation, comparison, financial-check, and quotation-approval endpoints are documented in `../docs/api-contract.md`. Migration `SupplierQuotations` adds their tables. In local SQLite development, `EnsureCreated` creates the schema on a fresh database; an existing local database created before this change must be recreated or migrated separately. In PostgreSQL, apply EF migrations before using these endpoints.

An Administrator must configure the current month's available budget. Finance reads the current remaining budget from `GET /api/config/budgets/current`, confirms a specific quotation, and then approves it when two or three valid quotations exist. Approval deducts the selected quotation's grand total atomically; confirmation alone does not reserve funds. No Approver monetary limit is configured or checked. DB-02 integration with Kiên is still needed for the final budget model and refund behavior. XML import/export and XSD validation are covered by QA-03.

After entering two or three valid quotations, Procurement must call `POST /api/requests/{requestId}/quotations/submit` with the current `{ "version": n }`. This works both for the initial submission from `NeedApproved` and resubmission from `QuotationReturned`. It moves the request to `QuotationSubmitted`; Finance can only check, return, reject or approve quotations after this step. Procurement cannot add or delete quotations while they are submitted.

## Issue #5 order and receiving flow

After quotation approval, Procurement creates one PO from the selected quotation. Finance records one or more receipt batches, signs handover after full receipt, records document transfer, and closes the request. These endpoints and JSON bodies are listed in `../docs/api-contract.md`. Apply the `OrdersAndReceiving` migration to PostgreSQL; a fresh SQLite development database is needed when using `EnsureCreated`.

Quotation return now uses `QuotationReturned` and goes back to Procurement for resubmission. Quotation rejection is terminal. The temporary budget model from issue #4 still needs reconciliation with Kiên's DB-02 work.
