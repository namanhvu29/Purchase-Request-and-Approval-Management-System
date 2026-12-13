# XML Báo giá & Kiểm tra XSD (`xml-samples`)

**Phụ trách:** Mạnh (`QA-01`, `QA-03`).  
**Trạng thái:** Bản đề xuất kỹ thuật (đáp ứng đủ 7 nhóm trường `[Đề]` bắt buộc), chờ Nam Anh (Backend) và Kiên (Database) rà soát khi chốt hợp đồng báo giá (`BE-03`).

## 1. Danh sách tệp
- [quotation.xsd](quotation.xsd) — Schema **XSD 1.0** (`targetNamespace="urn:ssi03:quotation:v1"`) kiểm tra:
  1. **Nhà cung cấp (`supplier`):** mã, tên (bắt buộc), MST/email/SĐT (tùy chọn).
  2. **Thời hạn hiệu lực (`issuedDate`, `validUntil`):** chuẩn `xs:date` (`YYYY-MM-DD`).
  3. **Tiền tệ (`currency`):** 3 chữ cái in hoa `[A-Z]{3}` (ví dụ `VND`).
  4. **Các dòng hàng (`lines/line`):** tối thiểu 1 dòng hàng, `lineNumber` duy nhất, `quantity` nguyên dương (`>= 1`).
  5. **Giá (`unitPrice`, `lineSubtotal`, `subtotal`, `grandTotal`):** số thập phân tối đa 2 chữ số, `unitPrice > 0`.
  6. **Thuế (`taxRate`, `lineTaxAmount`, `taxAmount`):** `taxRate` từ `0..100`, tiền thuế `>= 0`.
  7. **Giao hàng (`delivery`):** `leadTimeDays >= 0`, `shippingFee >= 0`, `promisedDate` (`xs:date`, tùy chọn).
- [quotation-valid.xml](quotation-valid.xml) — 1 mẫu XML hợp lệ đầy đủ 7 nhóm trường.
- [quotation-invalid-missing-fields.xml](quotation-invalid-missing-fields.xml) — Mẫu sai #1 (thiếu `<currency>`, thiếu `<supplier>`, `<lines>` rỗng).
- [quotation-invalid-constraints.xml](quotation-invalid-constraints.xml) — Mẫu sai #2 (sai định dạng ngày, mã tiền tệ sai, `quantity = 0`, `unitPrice < 0`, `taxRate > 100`).

## 2. Lưu ý kỹ thuật khi tích hợp Backend (`QA-03`)
- `.NET XmlSchemaSet` chỉ hỗ trợ **XSD 1.0** (không hỗ trợ `xs:assert` của XSD 1.1). Do đó:
  - **Tầng XSD:** chặn lỗi cú pháp, thiếu trường, sai kiểu dữ liệu, vi phạm miền giá trị ngay trước khi mở transaction DB.
  - **Tầng Business Validation (C#):** kiểm tra `validUntil >= issuedDate`, `grandTotal == subtotal + taxAmount + shippingFee`, khớp danh sách mặt hàng với đề xuất, kiểm tra trùng lặp báo giá và chỉ ghi DB khi hợp lệ 100%.
- **Bảo mật XXE:** Luôn cấu hình `DtdProcessing = DtdProcessing.Prohibit` và `XmlResolver = null` trên `XmlReaderSettings`.

## 3. Endpoint API & Kiểm chứng tự động (`QA-03`)
- `POST /api/requests/{requestId}/quotations/import-xml?version={int}` (`ProcurementOfficer`) — kiểm tra XSD 1.0 + XXE trước khi truy vấn/ghi DB; lỗi trả `400 ProblemDetails` kèm danh sách `errors` và không ghi dở dang.
- `GET /api/requests/{requestId}/quotations/{quoteId}/export-xml` — xuất XML UTF-8 hợp chuẩn `quotation.xsd`.

Chạy kiểm chứng XSD và tích hợp API XML từ thư mục gốc repo:

```powershell
dotnet test tests/PurchaseRequests.Tests --filter "FullyQualifiedName~QuotationXsdValidationTests|FullyQualifiedName~QuotationXmlApiTests"
```
