# Báo cáo Tổng hợp Đồ án SSI-03: Purchase Request and Approval Management System

> **Trạng thái bản thảo:** Đã đồng bộ theo trạng thái mới nhất trên `main` (`fb461c7`, ngày **16/12/2026**) sau khi hoàn tất triển khai **Railway + Cloudflare Pages**, nghiệm thu `QA-02` (11/11 smoke test), `QA-04` (17/17 E2E live), `DB-05` (`ERD_Final.pdf`, `DB-05-Done.md`, `AI-Usage/logs/kien.md`), gộp dòng trùng lặp (PR #48–#49, **48/48 xUnit tests**) và hoàn thiện bản Word chính thức `docs/SSI-03 Final Report.docx` (18 hình gồm 25 ảnh/sơ đồ, 19 bảng).

---

## Thông tin chung & Liên kết Triển khai Thực tế

- **Tên đề tài:** Purchase Request and Approval Management System (SSI-03)
- **Phạm vi:** Quản lý đề xuất mua sắm văn phòng phẩm nội bộ trong phạm vi một phòng ban, tiền tệ `VND`.
- **Repository GitHub:** https://github.com/namanhvu29/Purchase-Request-and-Approval-Management-System
- **URL Backend (Railway):** https://purchase-request-and-approval-management-system-production.up.railway.app
- **URL Swagger UI (Railway):** https://purchase-request-and-approval-management-system-production.up.railway.app/swagger
- **URL OpenAPI 3.x JSON:** https://purchase-request-and-approval-management-system-production.up.railway.app/openapi/v1.json
- **URL Health Check:** https://purchase-request-and-approval-management-system-production.up.railway.app/health
- **URL Frontend (Cloudflare Pages):** https://purchase-request-and-approval-management-system.pages.dev

*(Bảng đóng góp & xác nhận của 4 thành viên dẫn chiếu từ `AI-Usage/02-contribution-map.md`; tài khoản demo 5 vai trò gồm `admin`, `requester`, `approver`, `procurement`, `finance`, trong môi trường Production trên Railway được cấu hình qua `Auth__Users__0..4` với `PasswordHash` PBKDF2-HMAC-SHA256 và bootstrap một lần vào bảng `app_users` — còn `Auth:DemoPassword` chỉ dùng khi chạy Development cục bộ; mật khẩu demo bàn giao riêng cho giảng viên.)*

---

## Chương 1. Tổng quan & Yêu cầu Nghiệp vụ

### 1.1. Bối cảnh và phạm vi bài toán
Hệ thống SSI-03 số hóa quy trình mua sắm nội bộ khép kín cho một phòng ban với tiền tệ `VND`. Hệ thống không bao gồm cổng thanh toán trực tuyến, quản lý tồn kho sau bàn giao hay đa phòng ban/đa tiền tệ.

### 1.2. Các vai trò người dùng
1. **Requester (`requester`):** Tạo, sửa/xóa bản nháp (`Draft`) theo danh mục sản phẩm (không nhập giá dự kiến); gửi đề xuất (`Submitted`); sửa và gửi lại khi bị trả về (`Returned`); xem chi tiết và lịch sử kiểm toán.
2. **Approver (`approver`):** Duyệt toàn bộ nhu cầu (`NeedApproved`), trả lại (`Returned`) hoặc từ chối cuối (`Rejected`). Chỉ có một cấp duyệt và bị chặn tự duyệt đề xuất của chính mình (`403`).
3. **Procurement Officer (`procurement`):** Quản lý danh mục nhà cung cấp lọc theo nhóm hàng, nhập đủ **2–3 báo giá** hợp lệ (nhập tay JSON hoặc nhập qua XML chuẩn XSD 1.0), xuất XML, so sánh tổng giá (tiền hàng + thuế + phí giao) và thời gian giao, gửi sang Finance và lập tối đa **1 PO** từ báo giá được chọn.
4. **Finance Officer (`finance`):** Kiểm tra ngân sách tháng hiện tại (`GET /api/config/budgets/current`, `financial-check`), duyệt báo giá (trừ ngân sách tháng nguyên tử bằng SQL có điều kiện), trả lại hoặc từ chối báo giá; ghi nhận nhận hàng nhiều đợt, ký bàn giao, chuyển chứng từ và đóng quy trình (`Closed`); xem FO Dashboard, drill-down và xuất báo cáo CSV.
5. **Administrator (`admin`):** Quản lý người dùng (tạo, sửa, khóa/mở khóa thu hồi JWT tức thời qua `AuthVersion`, xóa mềm — chặn tự khóa/xóa và chặn vô hiệu hóa Admin cuối cùng) và cấu hình ngân sách tháng (`YYYY-MM`).

### 1.3. Quy tắc nghiệp vụ cốt lõi (`BR-01`–`BR-26`)
- Đề xuất ban đầu chỉ có danh mục sản phẩm, tên hàng, số lượng và lý do (**không nhập giá dự kiến**); đổi danh mục được thực hiện nguyên tử qua `PUT /api/requests/{id}/category`.
- Bắt buộc có **2 hoặc 3 báo giá** từ nhà cung cấp thuộc cùng danh mục (không có ngoại lệ 1 báo giá).
- Phê duyệt báo giá chỉ sử dụng ngân sách tháng do Finance quyết định (đã bỏ `ApprovalLimits` theo migration `BudgetOnlyApproval`); trừ ngân sách nguyên tử (`AvailableAmount >= amount`) chống ghi đè song song.
- Một đề xuất tối đa **1 PO** (unique index `RequestId`) cho **1 nhà cung cấp** với bản chụp đơn giá bất biến.
- Nhận hàng nhiều đợt: chỉ nhận đúng mặt hàng, **cấm giao thừa** (`409`); giao thiếu ghi nhận `PartiallyReceived`; chỉ đóng `Closed` khi `Received`, đã ký bàn giao và đã chuyển chứng từ.
- Lịch sử trạng thái (`request_history`) lưu đầy đủ người thao tác, thời gian UTC, trạng thái trước/sau, lý do và phiên bản (`version`).

---

## Chương 2. Kiến trúc Hệ thống & Cơ sở dữ liệu

### 2.1. Kiến trúc triển khai
Hệ thống áp dụng kiến trúc 3 tầng tách biệt, triển khai công khai 100%:
- **Frontend:** React 19 + TypeScript + Vite 8 + React Router 7 (21 routes theo 5 khu vực vai trò), triển khai trên **Cloudflare Pages** (`https://purchase-request-and-approval-management-system.pages.dev`, Node 22 qua `.node-version`, deep-link SPA trả `200 OK`).
- **Backend:** ASP.NET Core 10 Minimal API (**50 endpoints**), triển khai qua Docker multi-stage build trên **Railway** (`https://purchase-request-and-approval-management-system-production.up.railway.app`, bật Swagger với `ApiDocs__Enabled=true`).
- **Database:** **PostgreSQL** trên mạng riêng Railway (EF Core 10 + Npgsql; SQLite cục bộ cho phát triển và CI test).

```mermaid
flowchart LR
    UI["Frontend React (Cloudflare Pages)"] -->|"HTTPS REST + JSON + JWT Bearer"| API["ASP.NET Core 10 API (Railway)"]
    API -->|"EF Core + Npgsql"| DB[("PostgreSQL (Railway)")]
    API -->|"XSD 1.0 Validation + Anti-XXE"| XML["XML Báo giá (Import / Export)"]
    API -->|"OpenAPI 3.x"| SW["Swagger UI (/swagger)"]
```

### 2.2. Mô hình dữ liệu & Migrations (17 bảng runtime, 8 migrations)
`RequestDbContext` quản lý **17 bảng PostgreSQL** (`app_users`, `product_categories`, `catalog_items`, `purchase_requests`, `request_lines`, `request_history`, `suppliers`, `quotations`, `quotation_lines`, `quote_financial_checks`, `monthly_budgets`, `purchase_orders`, `purchase_order_lines`, `goods_receipts`, `goods_receipt_lines`, `handovers`, `document_transfers`) qua **8 migrations** tự động chạy khi khởi động:
1. `InitialRequests`
2. `SupplierQuotations`
3. `OrdersAndReceiving`
4. `ProductCategories` (7 danh mục: Stationery, Office Furniture, Computer Accessories, Printing Supplies, Pantry & Cleaning, Office Equipment, Other)
5. `MoreSampleSuppliers` (35 nhà cung cấp mẫu, 5 NCC/danh mục)
6. `AdminUsers`
7. `BudgetOnlyApproval` (loại bỏ `ApprovalLimits`, chuẩn hóa trừ ngân sách tháng nguyên tử)
8. `AccountLocking` (`IsLocked`, `LockedAtUtc`, `AuthVersion`)

*(Sơ đồ ERD chốt cuối 17 bảng khớp `RequestDbContext` lưu tại `docs/DB-05/ERD_Final.pdf` và đã nhúng vào `docs/SSI-03 Final Report.docx` tại Figure 13.)*

---

## Chương 3. Thiết kế & Triển khai Backend API

*(Chi tiết kỹ thuật tham chiếu đầy đủ từ `docs/backend-report-draft.md` và `docs/api-contract.md`.)*

- **Xác thực & Bảo mật:** JWT Bearer (HS256) kèm cơ chế thu hồi tức thời `AuthVersion`; mật khẩu băm `PBKDF2-HMAC-SHA256` (210.000 vòng, salt 16 byte, key 32 byte, `FixedTimeEquals`); giao dịch `IsolationLevel.Serializable` bảo vệ Admin cuối cùng; `ProblemDetails` (`application/problem+json`) thống nhất cho `400`, `401`, `403`, `404`, `409`.
- **Quy trình 12 trạng thái:** `Draft` → `Submitted` → (`Returned` / `Rejected` / `NeedApproved`) → `QuotationSubmitted` → (`QuotationReturned` / `Rejected` / `QuoteApproved`) → `Ordered` → (`PartiallyReceived` →) `Received` → `Closed`.
- **Tài liệu & Truy vấn:** Swagger UI live (`/swagger`, `200 OK`), OpenAPI 3.x JSON (`/openapi/v1.json`, 186.920 bytes, `200 OK`), hỗ trợ `Authorize` JWT Bearer, tìm kiếm, lọc trạng thái, sắp xếp an toàn và phân trang. *(Ảnh chụp Swagger UI trên Railway đã nhúng trong `docs/SSI-03 Final Report.docx` — Figure 21.)*

---

## Chương 4. Thiết kế & Tích hợp Frontend

- **Công nghệ:** React 19 + TypeScript + Vite 8 + React Router 7 (`frontend/`). Lưu phiên trên `sessionStorage`, bảo vệ tuyến đường theo 5 vai trò (`RequireRole`, trang `403`).
- **21 tuyến đường đã triển khai đầy đủ (`FE-01` → `FE-04`):**
  - Đăng nhập & bố cục điều hướng 5 vai trò (`LoginPage`, `AppLayout`, `ForbiddenPage`, `NotFoundPage`).
  - **Requester:** `MyRequestsPage`, `NewRequestPage`, `EditRequestPage`, `RequestDetailPage` (hỗ trợ danh mục sản phẩm + `Other`, lịch sử kiểm toán).
  - **Approver:** `NeedQueuePage` & `NeedReviewPage` (duyệt/trả/từ chối nhu cầu, giữ bộ lọc khi Back).
  - **Procurement Officer:** `QuotationRequestsPage`, `QuotationEntryPage` (bố cục 2 cột lọc NCC theo danh mục), `CompareQuotationsPage`, `SuppliersPage`, `PurchaseOrdersPage`, `NewOrderPage` (dùng chung form, tự đọc đơn giá từ `export-xml`), `OrderDetailPage`.
  - **Finance Officer:** `QuoteQueuePage`, `QuoteReviewPage` (hiển thị số dư ngân sách tháng thật), `ReceivingQueuePage`, `ReceivingPage` (nhận hàng nhiều đợt, xác nhận bàn giao), `DashboardPage` (4 KPI, 2 biểu đồ, bảng tổng hợp 7 danh mục).
  - **Administrator:** `UsersPage` (CRUD, khóa/mở khóa, xóa mềm, khóa nút tự khóa/xóa), `MonthlyBudgetPage` (cấu hình ngân sách tháng).
- *(15 ảnh chụp màn hình live trên Cloudflare Pages + ảnh DevTools Network Tab gọi API Railway trả `200 OK` đã nhúng đầy đủ trong `docs/SSI-03 Final Report.docx`.)*

---

## Chương 5. Trao đổi dữ liệu XML & Kiểm tra XSD

### 5.1. Cấu trúc Schema `quotation.xsd`
Schema chuẩn **XSD 1.0** (`targetNamespace="urn:ssi03:quotation:v1"`) được nhúng trực tiếp vào assembly backend (`EmbeddedResource`) và kiểm tra đủ **7 nhóm trường bắt buộc**:
1. Nhà cung cấp (`supplier/code`, `name`, `taxCode`, `contactEmail`, `contactPhone`)
2. Thời hạn hiệu lực (`issuedDate`, `validUntil` — kiểu `xs:date`)
3. Tiền tệ (`currency` — `[A-Z]{3}`)
4. Các dòng hàng (`lines/line`, tối thiểu 1 dòng, `lineNumber` duy nhất qua `xs:unique`, `quantity >= 1`)
5. Giá (`unitPrice > 0`, `lineSubtotal`, `subtotal`, `grandTotal`)
6. Thuế (`taxRate` trong `0..100`, `lineTaxAmount`, `taxAmount`)
7. Giao hàng (`leadTimeDays`, `promisedDate`, `shippingFee`)

### 5.2. Cơ chế kiểm tra, bảo mật và toàn vẹn giao dịch
- **Chặn XXE:** `XmlReaderSettings` luôn đặt `DtdProcessing = DtdProcessing.Prohibit`, `XmlResolver = null` và giới hạn payload tối đa 1 MB.
- **2 tầng kiểm tra trước khi chạm DB:**
  - *Tầng 1 (XSD 1.0):* Kiểm tra cấu trúc, trường bắt buộc, kiểu dữ liệu, miền giá trị qua `XmlSchemaSet`.
  - *Tầng 2 (Business Validation C#):* Kiểm tra `validUntil >= issuedDate`, công thức toán học từng dòng & tổng cộng (`grandTotal = subtotal + taxAmount + shippingFee`), khớp `requestId`, nhà cung cấp cùng danh mục, khớp mặt hàng và đúng số lượng đã duyệt.
- **Nguyên vẹn giao dịch (Atomic):** Mọi lỗi ở 2 tầng đều trả `400`/`409` (`ProblemDetails` kèm mảng `errors`) và **không lưu bất kỳ bản ghi nào vào DB**.
- **Bộ mẫu nộp kèm (`xml-samples/`):** `quotation.xsd`, `quotation-valid.xml` (hợp lệ), `quotation-invalid-missing-fields.xml` và `quotation-invalid-constraints.xml`.

---

## Chương 6. Tổng hợp dữ liệu, Dashboard & Đối chiếu tay (`DB-04` & `FE-04`)

- **3 API Dashboard cho Finance Officer (`FoDashboardEndpoints.cs`):**
  - `GET /api/dashboard/fo/summary`: 4 nhóm KPI (`requestCount`, `unquotedRequestCount`, `rejectedOrReturnedCount`, `totalQuotedRequestAmount`, `subtotalOrderAmount`, `totalTaxAmount`, `totalShippingFee`, `totalOrderAmount`, `awaitingDeliveryCount`, `fullyReceivedCount`, `missingQuantity`), chuỗi `orderAmountByDate`, phân bố `requestsByStatus` và bảng `categorySummary` đủ 7 danh mục.
  - `GET /api/dashboard/fo/details`: drill-down chi tiết từng dòng PO kèm thuế & phí giao phân bổ theo tỷ trọng `lineSubtotal / poSubtotal`.
  - `GET /api/dashboard/fo/export`: xuất báo cáo UTF-8 CSV (có BOM mở chuẩn tiếng Việt trên Excel).
- **Quy tắc dữ liệu chưa có báo giá (điều kiện K4):** Đề xuất chưa có báo giá vẫn tính vào `requestCount` và `unquotedRequestCount`, giá trị tiền giữ nguyên `null` (tuyệt đối không biến thành `0`).
- **Đối chiếu tính tay toàn bộ dữ liệu live trên Railway (`docs/DB-05/DB-05-Done.md` từ 9 file CSV PostgreSQL & Đơn E2E `PO-31A0C1A6` / Request `887d899d`, thuế 8%, phí giao 30.000 VND):**
  - Dòng 1 (`Giấy A4 Double A 80gsm`): `10 × 75.000 = 750.000,00`; tỷ trọng `76,9231%`; thuế `60.000,00`; phí giao phân bổ `23.076,92`; tổng dòng `833.076,92 VND`.
  - Dòng 2 (`Bút bi Thiên Long TL-027 xanh`): `50 × 4.500 = 225.000,00`; tỷ trọng `23,0769%`; thuế `18.000,00`; phí giao phân bổ `6.923,08`; tổng dòng `249.923,08 VND`.
  - **Tổng 3 PO live trên Railway PostgreSQL:** `PO-06DFF16B` (`61,60 VND`) + `PO-334E92A8` (`198.120,00 VND`) + `PO-31A0C1A6` (`1.083.000,00 VND`) = **`1.281.181,60 VND`** (`156/156/0` số lượng đặt/nhận/thiếu; `9` đề xuất hợp lệ, `5` chưa báo giá giữ `null`, `3` từ chối/trả lại) — khớp 100% số liệu FO Dashboard (`₫1,281,182` trên giao diện Cloudflare Pages).

---

## Chương 7. Bảo mật, Kiểm thử & Triển khai

### 7.1. Kiểm thử tự động (`tests/PurchaseRequests.Tests` — 48/48 Passed)
Bộ kiểm thử xUnit chạy trên .NET 10 và GitHub Actions CI (`.github/workflows/backend-ci.yml`) gồm **11 lớp test / 48 ca kiểm thử** đều đạt **48/48 Passed (0 Failed)**: `AuthApiTests`, `CategoryApiTests`, `CategoryChangeTests`, `DuplicateLineMergeTests`, `RequestApiTests`, `UserManagementApiTests`, `QuotationApiTests`, `QuotationXsdValidationTests`, `QuotationXmlApiTests`, `OrderFlowTests`, và `FoDashboardApiTests`.

### 7.2. Lỗi đã phát hiện & xử lý (`tests/bug-log.md`)
- **`BUG-001`:** Khóa file SQLite trên Windows ở `RequestApiFactory.Dispose()` → khắc phục bằng `SqliteConnection.ClearAllPools()` (PR #33).
- **Lỗi PowerShell 5.1 `ContentType` & UTF-8 JSON:** Sửa gắn `ContentType` có điều kiện trong `tests/smoke-test-api.ps1` (PR #46) và mã hóa `UTF-8` tường minh qua `Invoke-JsonApi` trong `tests/e2e-verify-deployed.ps1` (PR #47).

### 7.3. Kiểm thử triển khai thực tế (`QA-02`, `QA-04` — 100% Passed ngày 15/12/2026)
- **`tests/smoke-test-api.ps1` trên Railway & Cloudflare Pages:** **11/11 PASS** (`/health`, `/swagger`, `/openapi/v1.json` `200 OK`; CORS preflight `204`; deep-link `/finance/receipts` `200 OK`; đăng nhập đủ 5 vai trò; chặn `401`/`403`; đọc/ghi PostgreSQL thật).
- **`tests/e2e-verify-deployed.ps1` trên Railway PostgreSQL:** **17/17 PASS** (đề xuất `887d899d-0bec-410f-a0c2-71de3d813466` đi đủ 12 bước qua nhập XML chuẩn XSD, nhận hàng 2 đợt, chặn giao thừa `409`, bàn giao, chuyển chứng từ, đóng `Closed` với 19 bản ghi `request_history`, đối chiếu khớp Dashboard `+1.083.000,00 VND`).
- **Minh chứng Network Tab (điều kiện K1):** Trình duyệt tại `https://purchase-request-and-approval-management-system.pages.dev/finance/dashboard` gọi thật `GET https://purchase-request-and-approval-management-system-production.up.railway.app/api/dashboard/fo/summary` trả về `200 OK` kèm `Access-Control-Allow-Origin`.

---

## Chương 8. Công bố & Kiểm chứng sử dụng AI (`AI-Usage`)

Nhóm thực hiện đầy đủ 7 thành phần công bố AI bằng tiếng Anh trong thư mục `AI-Usage/`:
- Công cụ chính: Antigravity (Gemini), ChatGPT/Codex (Nam Anh), Claude Code (Trang).
- Nhật ký prompt tách riêng theo thành viên (`logs/namanh.md`, `logs/trang.md`, `logs/kien.md`, `logs/manh.md`), không chứa mật khẩu, khóa bí mật hay chuỗi kết nối thật.
- **5 trường hợp tiêu biểu nhóm sửa hoặc bác bỏ gợi ý AI:**
  1. **C1 (Mạnh):** Bác bỏ `<xs:assert>` (XSD 1.1) vì `.NET XmlSchemaSet` chỉ hỗ trợ XSD 1.0 → tách kiểm tra số học sang tầng C# (`eeea00f`, `c8bea38`).
  2. **C2 (Trang):** Bỏ trạng thái báo giá khỏi bộ lọc `My Requests` của `Requester` (`08679b2`).
  3. **C3 (Trang):** Thêm nút `Submit` kèm hộp thoại xác nhận trực tiếp trên form `New Request` (`7dc75a9`).
  4. **C4 (Trang):** Ẩn form nhập/so sánh báo giá sau khi duyệt và dùng chung form tạo PO đọc đơn giá từ `export-xml` (`18875c5`).
  5. **C5 (Nam Anh):** Sửa serialize enum số của trường `status` ở đơn hàng sang chuỗi `request.Status.ToString()`, phát hiện bởi `OrderFlowTests` (`8d1b0bb`).

---

## Chương 9. Kết luận & Hướng phát triển

### 9.1. Kết quả đạt được
Hệ thống đã hoàn thiện và triển khai công khai 100% quy trình khép kín một cấp phê duyệt mua sắm văn phòng phẩm từ lập đề xuất → duyệt nhu cầu → báo giá (JSON & XML/XSD) → kiểm tra & trừ ngân sách tháng nguyên tử → lập 1 PO → nhận hàng nhiều đợt → ký bàn giao → chuyển chứng từ → đóng quy trình và tổng hợp báo cáo Dashboard cho Finance Officer.

### 9.2. Giới hạn & Hướng phát triển
- Phạm vi hiện tại phục vụ 1 phòng ban với tiền tệ `VND`, lưu JWT trong `sessionStorage`, chưa có thông báo email/SMS hay xuất PDF phiếu bàn giao/PO.
- Hướng mở rộng: bổ sung thực thể `Department` vào `RequestDbContext` cho đa phòng ban/ngân sách riêng, nâng cấp refresh token HttpOnly, bổ sung Playwright E2E CI và xuất PDF chứng từ.
