# BE-05 / QA-02 — Kiểm chứng môi trường triển khai

**Cập nhật ngày 15/12/2026 (`QA-02` — `#18`):** Đã hoàn tất kiểm chứng API công khai trên Railway kết nối PostgreSQL, Swagger/OpenAPI, CORS và 5 tài khoản demo (không ghi mật khẩu/token vào repo). Phần kiểm thử toàn luồng nghiệp vụ E2E qua UI Cloudflare Pages tiếp tục theo dõi ở `QA-04` (`#20`).

## Bằng chứng đã kiểm chứng trực tiếp (15/12/2026)

- **URL Backend API (Railway):** `https://purchase-request-and-approval-management-system-production.up.railway.app`
- **URL Frontend (Cloudflare Pages):** `https://purchase-request-and-approval-management-system.pages.dev`

| Kiểm tra | Lệnh / Endpoint | Kết quả thực tế |
| --- | --- | --- |
| API Health | `GET /health` | **`200 OK`** (`{"status":"ok"}`) |
| Swagger & OpenAPI | `GET /swagger/index.html`, `GET /openapi/v1.json` | **`200 OK`** (`735 bytes` / `186.920 bytes`) |
| CORS (Pages → Railway) | `OPTIONS /api/auth/login` (`Origin: https://purchase-request-and-approval-management-system.pages.dev`) | **`204`**, `Access-Control-Allow-Origin` khớp chính xác |
| Smoke Test 5 vai trò & PostgreSQL | `.\tests\smoke-test-api.ps1` (`requester`, `approver`, `procurement`, `finance`, `admin`) | **11 / 11 Passed**: đăng nhập 5 vai trò `200`, sai mật khẩu `401`, thiếu token `401`, phân quyền Admin `200`/`403`, tạo `Draft` → thêm dòng → đọc → xóa trên PostgreSQL Railway (`204`) |
| Deep-link Cloudflare Pages | `GET https://purchase-request-and-approval-management-system.pages.dev/finance/receipts` | **`200 OK`** |
| Kiểm thử tự động cục bộ | `dotnet test tests/PurchaseRequests.Tests` trên `main` (`737999a`) | **42 / 42 Passed (0 Failed)** |

## Kiểm chứng E2E toàn luồng trên môi trường thật (`QA-04` — `#20`, 15/12/2026)

Chạy script lặp lại được `.\tests\e2e-verify-deployed.ps1` trực tiếp lên Railway API + PostgreSQL và Cloudflare Pages: **17 / 17 bước Passed (0 Failed)**.

- **Request ID kiểm chứng trên PostgreSQL Railway:** `887d899d-0bec-410f-a0c2-71de3d813466` (trạng thái cuối: **`Closed`**, tổng cộng **19 audit events** trong `/history`).
- **Luồng đã kiểm chứng qua API thật:**
  1. `requester` tạo `Draft` (`STATIONERY`) với 2 mặt hàng khớp `quotation-valid.xml` → `Submitted` → thử sửa sau gửi bị chặn **`409`**.
  2. `approver` trả lại (`Returned`) → `requester` sửa lý do & gửi lại → `approver` duyệt nhu cầu (`NeedApproved`).
  3. `procurement` thử gửi 2 file XML sai (`quotation-invalid-missing-fields.xml`, `quotation-invalid-constraints.xml`) → cả hai bị chặn **`400 ProblemDetails`** và số báo giá trong DB vẫn là `0`.
  4. `procurement` nhập XML hợp lệ (NCC `STA-BLUEBIRD`) → **`201 Created`**, xuất XML lại (`export-xml`) → **`200 OK`**; nhập thêm báo giá thứ 2 (`STA-CLIPSTAPLE`) → gửi Finance (`QuotationSubmitted`).
  5. `finance` xác nhận ngân sách tháng (`financial-check`) và duyệt chọn báo giá (`QuoteApproved`).
  6. `procurement` tạo **1 PO** (`Ordered`) → thử tạo PO thứ 2 bị chặn **`409`**.
  7. `finance` thử nhận thừa số lượng bị chặn (`400`/`409`) → nhận thiếu đợt 1 (`PartiallyReceived`) → thử đóng sớm bị chặn **`409`** → nhận đủ đợt 2 (`Received`) → ký bàn giao (`handover`) → chuyển chứng từ (`document-transfer`) → đóng quy trình (**`Closed`**).
  8. Kiểm tra Dashboard FO (`/api/dashboard/fo/summary`, `/details`, `/export` CSV): **`200 OK`**, số liệu phản ánh chính xác đơn vừa tạo (`Dashboard requests: 5`, tổng giá trị đơn tăng đúng `1,083,000.00` VND từ `198,181.60` lên `1,281,181.60` VND).

---

## Nhật ký kiểm tra trước đó (13/12/2026 — trước khi có URL công khai)

**Trạng thái cũ:** chưa thể chạy kiểm chứng môi trường triển khai; các nguồn hiện có không cung cấp URL frontend/API hoặc tài khoản demo ngoài Development. Nam Anh đã cung cấp một đường dẫn **trang quản trị Railway** cho project/service, nhưng xác nhận chưa có URL API công khai; đường dẫn quản trị không dùng được làm base URL cho `/health` hay Swagger.

## Bằng chứng đã kiểm tra

| Nguồn | Kết quả |
| --- | --- |
| Checkout `feat/issue-6-api-docs` | Không có URL Railway/Cloudflare Pages hay `.env.production`; `frontend/.env.example` để trống `VITE_API_BASE_URL`. Frontend trong checkout vẫn dùng màn hình nghiệp vụ giữ chỗ. |
| GitHub repository metadata và deployments API | Không có `homepage` và không có deployment record trả về tại thời điểm kiểm tra. Điều này không chứng minh Railway/Cloudflare chưa triển khai qua kênh khác. |
| PR #29 | `OPEN`, draft, head commit `9125929`; các sửa API/test mới trong workspace chưa có trên PR hay bản triển khai. |
| Các nhánh GitHub | Có `feat/issue-8-request-ui` với màn hình requester/approver và `feat/issue-13-db-02`, nhưng checkout `main` hiện chưa chứa các màn hình đó. Chưa xác định bản triển khai nào dùng các nhánh này. |
| Kiểm thử cục bộ | API xUnit chạy với SQLite qua `RequestApiFactory`; 26/26 test đạt, Release build 0 cảnh báo/lỗi. Đây không phải bằng chứng PostgreSQL hoặc URL công khai. |

## Cần có để hoàn tất mốc kiểm chứng

1. URL gốc frontend Cloudflare Pages và API Railway, kèm commit SHA/deployment ID của từng bản.
2. Xác nhận `ApiDocs__Enabled=true` nếu môi trường Railway không phải Development và cần kiểm tra `/swagger`/`/openapi/v1.json`.
3. Cách truy cập năm tài khoản demo ngoài Development qua kênh quản lý bí mật phù hợp; không ghi mật khẩu/token vào repo hoặc biên bản này. Backend ngoài Development cần `Auth:Users` với hash cho đủ năm vai trò, không dùng `Auth:DemoPassword`.
4. Xác nhận ba migration EF Core đã áp dụng vào PostgreSQL mục tiêu và nguồn seed dữ liệu demo.
5. Frontend có màn hình nghiệp vụ thật cho luồng tạo đề xuất → duyệt nhu cầu → báo giá/tài chính → PO → nhận đủ → bàn giao/chuyển chứng từ → `Closed`.

## Bài kiểm tra cần ghi bằng chứng khi có URL

| Bước | Bằng chứng đạt |
| --- | --- |
| API và Swagger | `/health` trả 200; `/swagger` mở; `/openapi/v1.json` có Bearer scheme, mã 201/204 và lỗi; ghi URL và thời điểm, không ghi token. |
| Tài khoản | Đăng nhập lần lượt năm vai trò; `/api/auth/me` trả đúng role; thử một thao tác bị chặn bằng 403. |
| Migration/PostgreSQL | Kiểm tra `__EFMigrationsHistory` có `InitialRequests`, `SupplierQuotations`, `OrdersAndReceiving`; tạo đề xuất từ UI, tải lại vẫn thấy cùng ID/phiên bản; xác nhận dữ liệu có trong PostgreSQL. |
| Luồng nghiệp vụ | Từ UI tạo đề xuất có dòng hàng, gửi, duyệt nhu cầu, thêm 2 báo giá, xác nhận tài chính, duyệt báo giá, lập một PO, nhận nhiều đợt, ký bàn giao, chuyển chứng từ, đóng. Ghi request ID, trạng thái/phiên bản ở mỗi bước và ảnh Network tab cho thấy frontend gọi đúng URL API. |
| Ca âm tính | Tự duyệt, PO thứ hai, nhận thừa/sai hàng và đóng sớm trả đúng 403/409 hoặc 400 theo hợp đồng; không làm thay đổi dữ liệu sau lỗi. |

**Chưa đánh dấu đạt bất kỳ bước môi trường triển khai nào** cho tới khi có URL và bằng chứng chạy trên bản đang triển khai.
