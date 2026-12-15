# Tài liệu bàn giao DB-05 — Module Báo cáo & FO Dashboard

## 1. Sơ đồ ERD (Entity-Relationship Diagram)

Sơ đồ dưới đây mô tả 17 thực thể nghiệp vụ chính trong `RequestDbContext` (ánh xạ tới schema `public` trên PostgreSQL cùng bảng `__EFMigrationsHistory` ghi nhận 8 migrations đã áp dụng):

```mermaid
erDiagram
    PRODUCT_CATEGORIES {
        string Code PK
        string Name
        int SortOrder
    }
    CATALOG_ITEMS {
        int Id PK
        string CategoryCode FK
        string Name
    }
    SUPPLIERS {
        guid Id PK
        string Name
        string Code
        string ContactEmail
        string CategoryCode FK
    }
    APP_USERS {
        string Username PK
        string DisplayName
        string Role
        string PasswordHash
        int AuthVersion
        bool IsLocked
        bool IsDeleted
        datetime CreatedAtUtc
        datetime UpdatedAtUtc
    }
    MONTHLY_BUDGETS {
        int MonthKey PK
        decimal AvailableAmount
    }
    PURCHASE_REQUESTS {
        guid Id PK
        string RequesterId
        string Reason
        string CategoryCode FK
        string Status
        int Version
        bool IsDeleted
        datetime CreatedAtUtc
        datetime UpdatedAtUtc
        guid SelectedQuotationId
    }
    REQUEST_LINES {
        guid Id PK
        guid RequestId FK
        string ProductName
        int CatalogItemId FK
        int Quantity
    }
    REQUEST_HISTORY {
        guid Id PK
        guid RequestId FK
        string Action
        string ActorId
        string FromStatus
        string ToStatus
        string Reason
        int Version
        datetime AtUtc
        string SnapshotJson
    }
    QUOTATIONS {
        guid Id PK
        guid RequestId FK
        guid SupplierId FK
        string Currency
        date ValidUntil
        int LeadTimeDays
        decimal ShippingFee
        decimal TaxRate
        datetime CreatedAtUtc
    }
    QUOTATION_LINES {
        guid Id PK
        guid QuotationId FK
        guid RequestLineId FK
        decimal UnitPrice
    }
    QUOTE_FINANCIAL_CHECKS {
        guid RequestId PK
        guid QuotationId FK
        string ConfirmedBy
        decimal AvailableBudget
        datetime ConfirmedAtUtc
    }
    PURCHASE_ORDERS {
        guid Id PK
        guid RequestId FK
        guid QuotationId FK
        guid SupplierId FK
        string SupplierName
        string Currency
        decimal Subtotal
        decimal TaxAmount
        decimal ShippingFee
        decimal GrandTotal
        string CreatedBy
        datetime CreatedAtUtc
    }
    PURCHASE_ORDER_LINES {
        guid Id PK
        guid PurchaseOrderId FK
        guid RequestLineId FK
        string ProductName
        int Quantity
        decimal UnitPrice
    }
    GOODS_RECEIPTS {
        guid Id PK
        guid PurchaseOrderId FK
        string RecordedBy
        datetime ReceivedAtUtc
    }
    GOODS_RECEIPT_LINES {
        guid Id PK
        guid GoodsReceiptId FK
        guid PurchaseOrderLineId FK
        int Quantity
    }
    HANDOVERS {
        guid PurchaseOrderId PK, FK
        string SignedBy
        datetime SignedAtUtc
        string Note
    }
    DOCUMENT_TRANSFERS {
        guid PurchaseOrderId PK, FK
        string TransferredBy
        datetime TransferredAtUtc
        string Note
    }

    PRODUCT_CATEGORIES ||--o{ CATALOG_ITEMS : "CategoryCode"
    PRODUCT_CATEGORIES ||--o{ PURCHASE_REQUESTS : "CategoryCode"
    PRODUCT_CATEGORIES ||--o{ SUPPLIERS : "CategoryCode"
    CATALOG_ITEMS o|--o{ REQUEST_LINES : "CatalogItemId"
    PURCHASE_REQUESTS ||--o{ REQUEST_LINES : "RequestId"
    PURCHASE_REQUESTS ||--o{ REQUEST_HISTORY : "RequestId"
    PURCHASE_REQUESTS ||--o{ QUOTATIONS : "RequestId"
    PURCHASE_REQUESTS ||--o| PURCHASE_ORDERS : "RequestId"
    PURCHASE_REQUESTS ||--o| QUOTE_FINANCIAL_CHECKS : "RequestId"
    REQUEST_LINES ||--o{ QUOTATION_LINES : "RequestLineId"
    SUPPLIERS ||--o{ QUOTATIONS : "SupplierId"
    SUPPLIERS ||--o{ PURCHASE_ORDERS : "SupplierId"
    QUOTATIONS ||--o{ QUOTATION_LINES : "QuotationId"
    QUOTATIONS ||--o{ PURCHASE_ORDERS : "QuotationId"
    QUOTATIONS ||--o{ QUOTE_FINANCIAL_CHECKS : "QuotationId"
    PURCHASE_ORDERS ||--o{ PURCHASE_ORDER_LINES : "PurchaseOrderId"
    PURCHASE_ORDERS ||--o{ GOODS_RECEIPTS : "PurchaseOrderId"
    PURCHASE_ORDERS ||--o| HANDOVERS : "PurchaseOrderId"
    PURCHASE_ORDERS ||--o| DOCUMENT_TRANSFERS : "PurchaseOrderId"
    PURCHASE_ORDER_LINES ||--o{ GOODS_RECEIPT_LINES : "PurchaseOrderLineId"
    GOODS_RECEIPTS ||--o{ GOODS_RECEIPT_LINES : "GoodsReceiptId"
```

---

## 2. Giải thích 6 công thức báo cáo & 5 quy ước nghiệp vụ

### A. 6 công thức báo cáo

1. **Giá trị yêu cầu:**

   $$
   \text{Giá trị yêu cầu} = \sum \left(\text{Quantity}_{\text{RequestLine}} \times \text{UnitPrice}_{\text{QuotationLine}}\right)
   $$

   * Chỉ phát sinh khi đề xuất đã có báo giá (không áp dụng cho đề xuất chưa có báo giá).
   * Trong `FoDashboardEndpoints.cs`, `totalQuotedRequestAmount` cộng tổng giá trị (`Subtotal + Tax + ShippingFee`, với $\text{Tax} = \text{RoundHalfAwayFromZero}(\text{Subtotal} \times \text{TaxRate} / 100, 2)$) của mọi báo giá hợp lệ thuộc các đề xuất thỏa bộ lọc (nếu có `supplierId` thì lọc theo báo giá của nhà cung cấp đó), chưa giới hạn riêng `SelectedQuotationId`.

2. **Giá trị được duyệt:**

   $$
   \text{Giá trị được duyệt} = \sum \left(\text{Quantity}_{\text{Approved}} \times \text{UnitPrice}_{\text{Reference}}\right)
   $$

   * Tính theo khối lượng/đề xuất đã được duyệt ứng với đơn giá tham chiếu của báo giá được chọn hoặc đơn hàng (`PurchaseOrder`) tương ứng.
   * `FoDashboardEndpoints.cs` hiện chưa tách riêng trường `approvedAmount` (chỉ có thống kê `requestsByStatus` và bản ghi kiểm tra tài chính `QuoteFinancialCheck`).

3. **Giá trị đã đặt:**

   $$
   \text{Subtotal}_{\text{Line}} = \text{Quantity}_{\text{PO\_Line}} \times \text{UnitPrice}_{\text{PO\_Line}}, \quad \text{GrandTotal}_{\text{PO}} = \text{Subtotal}_{\text{PO}} + \text{TaxAmount}_{\text{PO}} + \text{ShippingFee}_{\text{PO}}
   $$

   * Tính trực tiếp từ các dòng đơn mua hàng (`purchase_order_lines`) và tổng hợp ở cấp đơn (`purchase_orders` -> `subtotalOrderAmount`, `totalTaxAmount`, `totalShippingFee`, `totalOrderAmount`).

4. **Giá trị đã nhận:**

   $$
   \text{ReceivedQuantity}_{\text{Line}} = \sum \text{Quantity}_{\text{Receipt\_Line}}, \quad \text{Giá trị đã nhận} = \sum \left(\text{ReceivedQuantity}_{\text{Line}} \times \text{UnitPrice}_{\text{PO\_Line}}\right)
   $$

   * Cộng dồn số lượng đã nhận qua các đợt giao hàng (`goods_receipt_lines`) của từng dòng PO nhân với đơn giá PO. Trong `FoDashboardEndpoints.cs`, `details` và `export` trả `receivedQuantity` và `unitPrice` cho từng dòng.

5. **Chậm trễ:**

   $$
   \text{Chậm trễ (ngày)} = \max\left(0,\; \text{Ngày giao thực tế} - \text{Ngày cam kết giao}\right)
   $$

   * Nếu giao đúng hạn hoặc sớm hơn ngày cam kết thì số ngày chậm trễ bằng `0`.
   * Trong `FoDashboardEndpoints.cs` hiện chưa có logic tính tự động số ngày trễ hạn theo ngày cam kết; phần giao thiếu được đo bằng `RemainingQuantity = Math.Max(0, OrderedQuantity - ReceivedQuantity)` và `missingQuantity`.

6. **Chênh lệch báo giá:**

   $$
   \text{Chênh lệch báo giá} = \text{GrandTotal}_{\max} - \text{GrandTotal}_{\min}
   $$

   * Tính trên các báo giá hợp lệ của cùng một đề xuất mua hàng (bằng `0` nếu đề xuất có 0 hoặc 1 báo giá).

### B. 5 quy ước nghiệp vụ

1. **Phân bổ thuế và phí giao hàng:** Trên `PurchaseOrder`, `TaxAmount` và `ShippingFee` được lưu ở cấp đơn hàng và phân bổ theo tỷ trọng tiền hàng của từng dòng ($\text{LineSubtotal} / \text{PoSubtotal}$ khi $\text{PoSubtotal} > 0$, hoặc chia đều theo số dòng nếu $\text{PoSubtotal} = 0$ và có dòng hàng).
2. **Mốc ngày lọc theo tháng / khoảng thời gian:** Mặc định `toDate` là ngày UTC hiện tại và `fromDate` là ngày mùng 1 của tháng đó, lọc theo nửa khoảng $[\text{FromUtc}, \text{ToExclusiveUtc})$. Với `PurchaseRequest`, ưu tiên mốc `AtUtc` gần nhất có `ToStatus == RequestStatus.Submitted` trong `RequestHistory` (fallback về `CreatedAtUtc`); với `PurchaseOrder` và biểu đồ `orderAmountByDate`, dùng `CreatedAtUtc`.
3. **Xử lý đơn bị trả lại hoặc từ chối:** Nhóm trạng thái gồm `Rejected`, `Returned`, `QuotationReturned`. Đếm `rejectedOrReturnedCount` trên các đề xuất không xóa mềm (`!IsDeleted`) có trạng thái hiện tại hoặc lịch sử chuyển trạng thái (`RequestHistory.ToStatus`) thuộc nhóm này. Đề xuất `Draft` bị loại trừ mặc định trừ khi lọc đúng `status = Draft`.
4. **Tính toán khi giao thiếu hàng:** Tính `RemainingQuantity = Math.Max(0, OrderedQuantity - ReceivedQuantity)` theo từng dòng PO từ tổng các `GoodsReceiptLine`; đơn ở trạng thái `Ordered` hoặc `PartiallyReceived` thuộc nhóm đang chờ giao (`awaitingDeliveryCount`), còn `Received` hoặc `Closed` thuộc nhóm đã nhận đủ (`fullyReceivedCount`).
5. **Đề xuất chưa có báo giá:** Vẫn được tính vào số lượng đề xuất (`requestCount` và `unquotedRequestCount`), nhưng **không quy giá trị tiền về `0`** (trả `null` khi không có báo giá hợp lệ trong tập lọc).

---

## 3. Bảng đối chiếu số liệu tính tay vs dữ liệu thực tế trên database

Dữ liệu đối chiếu lấy từ các bảng thực tế trên PostgreSQL (`public` schema, ngày `2026-12-15`, bộ lọc bao trùm tháng `2026-12`):

| Chỉ tiêu | Giá trị tính tay (từ dữ liệu DB thực tế) | Cơ sở tính / Ghi chú đối chiếu |
| :--- | :---: | :--- |
| Tổng số đề xuất hợp lệ (`requestCount`) | **9** | 9 đề xuất `!IsDeleted` và `Status != Draft` (loại 2 bản ghi `IsDeleted = true` và 1 bản ghi `Draft`), đều có mốc `Submitted` trong `2026-12-15` |
| Đề xuất chưa có báo giá (`unquotedRequestCount`) | **5** | 5 đề xuất có 0 báo giá; chỉ đếm số lượng, không quy giá trị về `0` |
| Đề xuất trả lại / từ chối (`rejectedOrReturnedCount`) | **3** | Gồm `fa4165ef` (`Rejected`), `887d899d` (`Closed` nhưng lịch sử từng `Returned`), `0884d46f` (`NeedApproved` nhưng lịch sử từng `Returned`) |
| Tổng giá trị tất cả báo giá (`totalQuotedRequestAmount`) | **3,161,443.20** | Cộng `GrandTotal` cả 8 báo giá trên 4 đề xuất có báo giá (riêng 4 báo giá được chọn `SelectedQuotationId` có tổng `1,515,681.60`) |
| Tổng chênh lệch báo giá (`Max - Min` theo đề xuất) | **130,080.00** | Req `14738556`: `45,200.00` + Req `b2e615da`: `26,280.00` + Req `887d899d`: `58,600.00` + Req `20da5fd7`: `0.00` |
| Giá trị đã đặt — Tiền hàng (`subtotalOrderAmount`) | **1,143,060.00** | Khớp tổng `Subtotal` của 3 PO (`60.00 + 168,000.00 + 975,000.00`) và 6 dòng `purchase_order_lines` |
| Thuế trên PO (`totalTaxAmount`) | **93,120.60** | Tổng `TaxAmount` của 3 PO (`0.60 + 15,120.00 + 78,000.00`) |
| Phí giao hàng trên PO (`totalShippingFee`) | **45,001.00** | Tổng `ShippingFee` của 3 PO (`1.00 + 15,000.00 + 30,000.00`) |
| Tổng thanh toán trên PO (`totalOrderAmount`) | **1,281,181.60** | `1,143,060.00 + 93,120.60 + 45,001.00` |
| SL đặt / SL đã nhận / SL thiếu (`missingQuantity`) | **156 / 156 / 0** | 100% số lượng đặt trên 3 PO đã được nhận đủ qua 6 biên nhận (`goods_receipts` / `goods_receipt_lines`) |
| Giá trị hàng đã nhận (`ReceivedQty * UnitPrice`) | **1,143,060.00** | Khớp 100% tổng `Subtotal` của 3 PO (chưa tính thuế/phí giao) |
| Đang chờ giao / Đã nhận đủ (`awaitingDeliveryCount` / `fullyReceivedCount`) | **0 / 3** | 3 PO đều ở trạng thái `Received` hoặc `Closed`; không có PO nào ở `Ordered` hoặc `PartiallyReceived` |

### Chi tiết từng đơn mua hàng (PO) đối chiếu

| PO (8 ký tự đầu) | Trạng thái Request | SL đặt / nhận / thiếu | Tiền hàng (`Subtotal`) | Thuế (`TaxAmount`) | Phí ship (`ShippingFee`) | Tổng (`GrandTotal`) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `06dff16b` | `Received` | `60 / 60 / 0` | `60.00` | `0.60` | `1.00` | `61.60` |
| `334e92a8` | `Received` | `36 / 36 / 0` | `168,000.00` | `15,120.00` | `15,000.00` | `198,120.00` |
| `31a0c1a6` | `Closed` | `60 / 60 / 0` | `975,000.00` | `78,000.00` | `30,000.00` | `1,083,000.00` |
| **Tổng cộng** | — | **156 / 156 / 0** | **1,143,060.00** | **93,120.60** | **45,001.00** | **1,281,181.60** |