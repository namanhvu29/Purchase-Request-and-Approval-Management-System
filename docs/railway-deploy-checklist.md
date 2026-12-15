# Checklist Triển khai Backend API + PostgreSQL lên Railway (`QA-02`)

Tài liệu hướng dẫn dựng service **Backend API** nối với **Postgres** trên Railway (kết hợp kiểm thử `QA-02`).

---

## 1. Cấu hình Service Backend API trên Railway
1. Trong Project Railway của nhóm (đã có sẵn service `Postgres`), chọn **New → GitHub Repo** trỏ tới `namanhvu29/Purchase-Request-and-Approval-Management-System`.
2. Chọn nhánh/commit đã thống nhất với người phụ trách database. Ở mục **Settings → Build**:
   - **Root Directory:** để trống (thư mục gốc repo, để `Dockerfile` copy được cả `backend/PurchaseRequests.Api/` và `xml-samples/quotation.xsd`).
   - **Dockerfile Path:** `backend/PurchaseRequests.Api/Dockerfile`.
3. Ở mục **Settings → Networking**: bật **Generate Domain** để lấy URL công khai dạng `https://<domain>.up.railway.app`.

---

## 2. Biến môi trường bắt buộc (Variables)

> [!IMPORTANT]
> `Program.cs` dùng `Npgsql` (`UseNpgsql`), **không nhận trực tiếp URI `postgresql://...` của `DATABASE_URL`**. Cần ghép theo định dạng ADO.NET từ các biến của service `Postgres`:

| Biến môi trường | Giá trị mẫu / Tham chiếu Railway | Ghi chú |
| --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Bắt buộc dùng PostgreSQL, tắt tạo demo user tự động |
| `ConnectionStrings__PurchaseRequests` | `Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}};SSL Mode=Prefer;Trust Server Certificate=true` | Chuỗi kết nối Npgsql chuẩn tới service `Postgres` |
| `Auth__Issuer` | `ssi03-api` | Khớp JWT validation |
| `Auth__Audience` | `ssi03-web` | Khớp JWT validation |
| `Auth__SigningKey` | *(Chuỗi bí mật ngẫu nhiên ≥ 32 byte)* | Không commit lên Git |
| `Auth__Users__0__Username`, `DisplayName`, `Role`, `PasswordHash` (lặp lại cho chỉ số `1`..`4`) | Khai báo đủ 5 vai trò `Requester`, `Approver`, `ProcurementOfficer`, `FinanceOfficer`, `Administrator` | Tạo từng hash bằng `dotnet run --project backend/PurchaseRequests.Api -- hash-password`; không dùng `Auth__DemoPassword` trong Production |
| `Cors__AllowedOrigins__0` | `https://<cloudflare-pages-domain>.pages.dev` | Origin chính xác của Frontend |
| `ApiDocs__Enabled` | `true` *(tùy chọn khi demo)* | Mở `/openapi/v1.json` / Swagger nếu cần |

---

## 3. Kiểm tra sau khi Deploy (`QA-02`)
1. Chốt schema với Kiên trước khi chạy migration. `main` tại commit `13d9bdf` có **4 migration** theo thứ tự: `InitialRequests`, `SupplierQuotations`, `OrdersAndReceiving`, `ProductCategories`. Migration thứ tư seed danh mục sản phẩm và nhà cung cấp mẫu. Backend hiện chưa có bảng/seed `Department`; cần xác nhận migration bổ sung cho phần này. API không tự chạy migration trong Production. Ghi lại commit deploy và danh sách migration thực tế trong `__EFMigrationsHistory`.
2. Kiểm tra `/health`, đăng nhập đủ 5 tài khoản, và thử thao tác ghi/đọc dữ liệu để xác nhận kết nối PostgreSQL. `/health` chỉ kiểm tra tiến trình API, không kiểm tra database.
3. Chạy script kiểm thử lặp lại được từ máy cá nhân (script hiện dùng cùng một mật khẩu cho 5 tài khoản):
   ```powershell
   .\tests\smoke-test-api.ps1 -BaseUrl "https://<domain>.up.railway.app" -DemoPassword "<mat-khau>"
   ```
4. Gửi URL gốc API công khai và commit deploy cho người kiểm thử; chuyển mật khẩu demo qua kênh riêng. Lưu lại kết quả `PASS` làm minh chứng đóng Issue `#18` (`QA-02`).
