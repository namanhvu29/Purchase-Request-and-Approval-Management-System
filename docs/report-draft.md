# Báo cáo Tổng hợp Đồ án SSI-03: Purchase Request and Approval Management System

> **Trạng thái bản thảo:** Tổng hợp phần tĩnh từ mã nguồn và tài liệu tính đến **14/12/2026** (`main` commit `15250de`). Các vị trí đánh dấu `[CHÈN ...]` sẽ được điền sau khi hoàn tất `FE-04`, `DB-04..05`, triển khai Railway + Cloudflare Pages và kiểm thử E2E (`QA-04`).

---

## Thông tin chung & Bảng đóng góp

- **Tên đề tài:** Purchase Request and Approval Management System (SSI-03)
- **Phạm vi:** Quản lý đề xuất mua sắm văn phòng phẩm cho một công ty nhỏ trong phạm vi một phòng ban.
- **Repository GitHub:** `https://github.com/namanhvu29/Purchase-Request-and-Approval-Management-System`
- **URL Backend (Railway):** `[CHÈN URL RAILWAY]`
- **URL Frontend (Cloudflare Pages):** `[CHÈN URL CLOUDFLARE PAGES]`

*(Bảng đóng góp & xác nhận của 4 thành viên dẫn chiếu từ `AI-Usage/02-contribution-map.md`.)*

---

## Chương 1. Tổng quan & Yêu cầu Nghiệp vụ

### 1.1. Bối cảnh và phạm vi bài toán
Hệ thống SSI-03 giải quyết quy trình mua sắm văn phòng phẩm nội bộ trong một phòng ban duy nhất (vẫn lưu thực thể `Department` để đáp ứng chuẩn tổng hợp của đề bài). Hệ thống không xử lý dịch vụ, không xử lý tồn kho sau bàn giao và không xử lý thanh toán sau bước chuyển chứng từ cho kế toán.

### 1.2. Các vai trò người dùng
1. **Requester:** Tạo, sửa/xóa bản nháp (`Draft`); gửi đề xuất (`Submitted`); sửa và gửi lại khi bị trả về (`Returned`). Sau khi gửi không tự sửa.
2. **Approver:** Cấp quản lý trực tiếp duyệt toàn bộ nhu cầu (`NeedApproved`), trả lại (`Returned`) hoặc từ chối (`Rejected`). Chỉ có một cấp duyệt và bị chặn tự duyệt đề xuất của chính mình.
3. **Procurement Officer:** Quản lý nhà cung cấp, nhập đủ **2–3 báo giá** hợp lệ (nhập tay hoặc qua XML), so sánh theo tổng giá (tiền hàng + thuế + phí giao) và thời gian giao, gửi sang kế toán và lập tối đa **1 PO** từ báo giá được chọn.
4. **Finance Officer:** Kiểm tra ngân sách tháng và hạn mức duyệt trước khi chọn/duyệt báo giá (`QuoteApproved`), ghi nhận các đợt nhận hàng, đối soát số lượng, ký bàn giao, chuyển chứng từ và đóng quy trình (`Closed`).
5. **Administrator:** Quản lý cấu hình (ngân sách tháng, hạn mức duyệt) và kiểm tra quyền hệ thống; không tham gia phê duyệt nghiệp vụ.

### 1.3. Quy tắc nghiệp vụ cốt lõi
- Đề xuất ban đầu chỉ có tên hàng, số lượng và lý do (**không nhập giá dự kiến**).
- Bắt buộc có **2 hoặc 3 báo giá** (không có ngoại lệ 1 báo giá); ưu tiên tổng giá thấp nhất, hòa giá xét thời gian giao ngắn hơn.
- Một đề xuất tối đa **1 PO** cho **1 nhà cung cấp**.
- Nhận hàng nhiều đợt: chỉ nhận đúng mặt hàng, **cấm giao thừa** (vượt PO hoặc số lượng duyệt); giao thiếu ghi nhận `PartiallyReceived` chờ đợt sau; chỉ đóng `Closed` khi nhận đủ, ký bàn giao và chuyển chứng từ.
- Lịch sử trạng thái và dấu vết kiểm toán lưu đầy đủ người thao tác, thời gian, trạng thái trước/sau, lý do, phiên bản (`version`) và snapshot.

`[CHÈN SƠ ĐỒ USE CASE 5 VAI TRÒ]`

---

## Chương 2. Kiến trúc Hệ thống & Cơ sở dữ liệu

### 2.1. Kiến trúc triển khai
Hệ thống áp dụng kiến trúc 3 tầng tách biệt:
- **Frontend:** Ứng dụng web Single Page Application (React 19 + TypeScript + Vite) triển khai trên **Cloudflare Pages**.
- **Backend:** ASP.NET Core 10 Minimal API triển khai trên **Railway** (qua Docker multi-stage build).
- **Database:** **PostgreSQL** trên cùng project Railway (dùng SQLite cục bộ cho môi trường phát triển và integration test).

```mermaid
flowchart LR
    UI["Frontend React (Cloudflare Pages)"] -->|"HTTPS REST + JSON + JWT Bearer"| API["ASP.NET Core 10 API (Railway)"]
    API -->|"EF Core + Npgsql"| DB[("PostgreSQL (Railway)")]
    API -->|"XSD 1.0 Validation"| XML["XML Báo giá (Import / Export)"]
    API -->|"OpenAPI 3.x"| SW["Swagger UI"]
```

### 2.2. Mô hình dữ liệu & Migrations
Backend hiện sử dụng `RequestDbContext` (Entity Framework Core) với 3 migration PostgreSQL:
1. `InitialRequests`: bảng `purchase_requests`, `request_lines`, `request_history`.
2. `SupplierQuotations`: bảng `suppliers`, `quotations`, `quotation_lines`, `monthly_budgets`, `approval_limits`, `quote_financial_checks`.
3. `OrdersAndReceiving`: bảng `purchase_orders`, `purchase_order_lines`, `goods_receipts`, `goods_receipt_lines`.

`[CHÈN SƠ ĐỒ ERD HOÀN CHỈNH TỪ KIÊN VÀ GHI CHÚ HỢP NHẤT DB]`

---

## Chương 3. Thiết kế & Triển khai Backend API

*(Chi tiết kỹ thuật tham chiếu đầy đủ từ `docs/backend-report-draft.md` của Nam Anh.)*

- **Xác thực & Bảo mật:** JWT Bearer (HMAC-SHA256), mật khẩu băm `PBKDF2-HMAC-SHA256` (210.000 vòng, salt 16 byte, key 32 byte, so sánh hằng số thời gian). Cấu hình `ProblemDetails` (`application/problem+json`) thống nhất cho `400`, `401`, `403`, `404`, `409`.
- **Quy trình 12 trạng thái:** `Draft` → `Submitted` → (`Returned` / `Rejected` / `NeedApproved`) → `QuotationSubmitted` → (`QuotationReturned` / `Rejected` / `QuoteApproved`) → `Ordered` → (`PartiallyReceived` →) `Received` → `Closed`.
- **Tài liệu & Truy vấn:** Swagger UI (`/swagger`), OpenAPI JSON (`/openapi/v1.json`), tìm kiếm, lọc trạng thái, sắp xếp ổn định và phân trang.

`[CHÈN ẢNH SWAGGER UI TRÊN RAILWAY]`

---

## Chương 4. Thiết kế & Tích hợp Frontend

- **Công nghệ:** React 19 + TypeScript + Vite + React Router (`frontend/`). Lưu phiên đăng nhập trên `sessionStorage`, kiểm soát điều hướng theo vai trò (`RequireRole`, trang `403`).
- **Các màn hình đã triển khai (`FE-01` → `FE-03`):**
  - Đăng nhập & bố cục điều hướng 5 vai trò (`LoginPage`, `AppLayout`).
  - **Requester:** `MyRequestsPage` (lọc trạng thái, phân trang), `NewRequestPage`, `EditRequestPage`, `RequestDetailPage` (xử lý `Draft`, `Returned`, thanh tiến độ).
  - **Approver:** `NeedQueuePage` & `NeedReviewPage` (Approve / Return / Reject có xác nhận, tự động ẩn nút với đề xuất do chính Approver lập).
  - **Procurement Officer:** `QuotationRequestsPage`, `QuotationEntryPage`, `CompareQuotationsPage` (nhập 2–3 báo giá, so sánh tổng giá/thời gian giao, gửi Finance), `PurchaseOrdersPage` & `NewOrderPage` & `OrderDetailPage`.
  - **Finance Officer:** `QuoteQueuePage` & `QuoteReviewPage` (kiểm tra ngân sách, duyệt/trả/từ chối báo giá).
- **Phần chờ tích hợp (`FE-04`):** Giao diện nhận hàng nhiều đợt, bàn giao, đóng quy trình và Dashboard.

`[CHÈN ẢNH CHỤP CÁC MÀN HÌNH CHÍNH TRÊN CLOUDFLARE PAGES]`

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
  - *Tầng 2 (Business Validation C#):* Kiểm tra `validUntil >= issuedDate`, công thức toán học từng dòng & tổng cộng (`grandTotal = subtotal + taxAmount + shippingFee`), khớp `requestId`, khớp mặt hàng và đúng số lượng đã duyệt.
- **Nguyên vẹn giao dịch (Atomic):** Nếu có bất kỳ lỗi nào, API trả `400`/`409` (`ProblemDetails` kèm mảng `errors`) và **không lưu bất kỳ bản ghi nào vào DB**.
- **Bộ mẫu nộp kèm (`xml-samples/`):** `quotation.xsd`, `quotation-valid.xml` (hợp lệ), `quotation-invalid-missing-fields.xml` (thiếu `currency`, `supplier`, `lines` rỗng) và `quotation-invalid-constraints.xml` (sai định dạng ngày, mã tiền tệ sai, `quantity=0`, `unitPrice<0`, `taxRate=120`).

`[CHÈN ẢNH KẾT QUẢ CHẠY TEST XML HỢP LỆ VÀ 2 XML SAI]`

---

## Chương 6. Tổng hợp dữ liệu, Dashboard & Báo cáo

`[CHỜ KIÊN (DB-04, DB-05) & TRANG (FE-04): ĐIỀN 6 CÔNG THỨC CHI TIẾT, QUY TẮC GIÁ TRỊ CHƯA CÓ BÁO GIÁ KHÔNG QUY VỀ 0, BẢNG ĐỐI CHIẾU TÍNH TAY VS API, VÀ ẢNH DASHBOARD (≥ 3 KPI, BẢNG, 2 BIỂU ĐỒ)]`

---

## Chương 7. Bảo mật, Kiểm thử & Triển khai

### 7.1. Kiểm thử tự động (`tests/PurchaseRequests.Tests`)
Bộ kiểm thử xUnit chạy trên .NET 10 gồm **26 test cases** bao phủ:
- `AuthApiTests`: đăng nhập 5 vai trò, `401` khi sai mật khẩu/thiếu token, `403` khi sai vai trò.
- `RequestApiTests`: tạo/sửa/xóa `Draft`, gửi, trả lại, sửa & gửi lại, từ chối cuối, chặn tự duyệt, tìm kiếm/lọc/phân trang.
- `QuotationApiTests`: kiểm tra bắt buộc 2–3 báo giá, kiểm tra ngân sách/hạn mức, trả lại & từ chối báo giá.
- `OrderFlowTests`: tạo tối đa 1 PO, chặn nhận sai mặt hàng/giao thừa, nhận thiếu nhiều đợt, ký bàn giao, chuyển chứng từ và đóng quy trình.
- `QuotationXsdValidationTests` & `QuotationXmlApiTests`: xác thực XSD 1.0, chống XXE, round-trip import/export XML hợp lệ và chứng minh rollback/0 ghi DB khi XML sai.

### 7.2. Lỗi đã phát hiện & xử lý (`tests/bug-log.md`)
- **`BUG-001`:** Khi chạy integration test SQLite trên Windows, `RequestApiFactory.Dispose()` gặp `IOException` do connection pool chưa nhả khóa file `.db` tạm → khắc phục bằng `SqliteConnection.ClearAllPools()` giúp toàn bộ test suite chạy ổn định trên cả Windows và Linux.

### 7.3. Kiểm thử triển khai thực tế (`QA-02`, `QA-04`)
`[CHÈN KẾT QUẢ CHẠY smoke-test-api.ps1 TRÊN RAILWAY, ẢNH NETWORK TAB CLOUDFLARE PAGES → RAILWAY, VÀ BIÊN BẢN E2E]`

---

## Chương 8. Công bố & Kiểm chứng sử dụng AI (`AI-Usage`)

Nhóm thực hiện đầy đủ 7 thành phần công bố AI trong thư mục `AI-Usage/`:
- Công cụ chính sử dụng: Antigravity (Gemini), ChatGPT/Codex (Nam Anh), Claude Code (Trang).
- Nhật ký prompt tách riêng theo từng thành viên (`logs/namanh.md`, `logs/trang.md`, `logs/kien.md`, `logs/manh.md`), tuyệt đối không lưu mật khẩu, khóa bí mật hoặc chuỗi kết nối thật.
- **Các trường hợp tiêu biểu nhóm sửa hoặc bác bỏ gợi ý AI (`AI-Usage/03-ai-corrections.md`):**
  1. **C1 (Mạnh):** Bác bỏ gợi ý dùng `<xs:assert>` (XSD 1.1) vì `.NET XmlSchemaSet` chỉ hỗ trợ XSD 1.0 → tách kiểm tra số học sang tầng C# ngay sau XSD.
  2. **C2 (Trang):** Sửa lại bộ lọc trang `My Requests` khi AI đưa cả trạng thái báo giá vào màn hình của `Requester`.
  3. **C3 (Trang):** Bổ sung nút `Submit` kèm hộp thoại xác nhận trực tiếp trên form tạo đề xuất (thay vì buộc lưu nháp rồi mới gửi ở trang khác).
  4. **C4 (Trang):** Sửa màn hình `Approved Requests` & `Create Purchase Order` (ẩn form nhập báo giá sau khi duyệt, dùng chung form tạo PO và tự điền đơn giá từ API xuất XML).

---

## Chương 9. Kết luận & Hướng phát triển

### 9.1. Kết quả đạt được
Hệ thống hoàn thiện quy trình khép kín một cấp phê duyệt mua sắm văn phòng phẩm từ lập đề xuất → duyệt nhu cầu → báo giá (JSON & XML/XSD) → kiểm tra ngân sách/hạn mức → PO → nhận nhiều đợt → bàn giao → đóng quy trình và tổng hợp báo cáo.

### 9.2. Giới hạn & Hướng phát triển
- Phạm vi hiện giới hạn trong 1 phòng ban và tiền tệ `VND`.
- Chưa bao gồm quy trình thanh toán sau chuyển chứng từ và quản lý tồn kho sau bàn giao; có thể mở rộng ở các giai đoạn tiếp theo.
