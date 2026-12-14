# Checklist Triển khai Backend API + PostgreSQL lên Railway (`QA-02`)

Tài liệu hướng dẫn dựng service **Backend API** nối với **Postgres** trên Railway (kết hợp kiểm thử `QA-02`).

---

## 1. Cấu hình Service Backend API trên Railway
1. Trong Project Railway của nhóm (đã có sẵn service `Postgres`), chọn **New → GitHub Repo** trỏ tới `namanhvu29/Purchase-Request-and-Approval-Management-System`.
2. Ở mục **Settings → Build**:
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
| `Auth__Users__0__Username`..`4` | Khai báo đủ 5 vai trò + `PasswordHash` PBKDF2 | Tạo hash bằng `dotnet run --project backend/PurchaseRequests.Api -- hash-password` |
| `Cors__AllowedOrigins__0` | `https://<cloudflare-pages-domain>.pages.dev` | Origin chính xác của Frontend |
| `ApiDocs__Enabled` | `true` *(tùy chọn khi demo)* | Mở `/openapi/v1.json` / Swagger nếu cần |

---

## 3. Kiểm tra sau khi Deploy (`QA-02`)
1. Chạy EF Core migration vào PostgreSQL trên Railway (sau khi Nam Anh & Kiên chốt hợp nhất DB).
2. Chạy script kiểm thử lặp lại được từ máy cá nhân:
   ```powershell
   .\tests\smoke-test-api.ps1 -BaseUrl "https://<domain>.up.railway.app" -DemoPassword "<mat-khau>"
   ```
3. Lưu lại kết quả `PASS` làm minh chứng đóng Issue `#18` (`QA-02`).
