# DB-05 Handover Document — Reporting Module & FO Dashboard

## 1. Entity-Relationship Diagram (ERD)

The diagram below describes the 17 core business entities in `RequestDbContext` (mapped to the `public` schema in PostgreSQL alongside `__EFMigrationsHistory` recording 8 applied migrations):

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

## 2. Explanation of the 6 Reporting Formulas & 5 Business Rules

### A. 6 Reporting Formulas

1. **Requested Value (Quoted Amount):**

   $$
   \text{Requested Value} = \sum \left(\text{Quantity}_{\text{RequestLine}} \times \text{UnitPrice}_{\text{QuotationLine}}\right)
   $$

   * Only applies once a request has quotations (not applicable to unquoted requests).
   * In `FoDashboardEndpoints.cs`, `totalQuotedRequestAmount` sums the total value (`Subtotal + Tax + ShippingFee`, where $\text{Tax} = \text{RoundHalfAwayFromZero}(\text{Subtotal} \times \text{TaxRate} / 100, 2)$) of all valid quotations belonging to requests matching the filters (filtered by supplier if `supplierId` is provided), without restricting solely to `SelectedQuotationId`.

2. **Approved Value:**

   $$
   \text{Approved Value} = \sum \left(\text{Quantity}_{\text{Approved}} \times \text{UnitPrice}_{\text{Reference}}\right)
   $$

   * Calculated from approved quantities/requests using the reference unit price of the selected quotation or corresponding purchase order (`PurchaseOrder`).
   * `FoDashboardEndpoints.cs` does not currently expose a separate `approvedAmount` field (providing `requestsByStatus` breakdowns and `QuoteFinancialCheck` records instead).

3. **Ordered Value:**

   $$
   \text{Subtotal}_{\text{Line}} = \text{Quantity}_{\text{PO\_Line}} \times \text{UnitPrice}_{\text{PO\_Line}}, \quad \text{GrandTotal}_{\text{PO}} = \text{Subtotal}_{\text{PO}} + \text{TaxAmount}_{\text{PO}} + \text{ShippingFee}_{\text{PO}}
   $$

   * Calculated directly from purchase order lines (`purchase_order_lines`) and aggregated at the order level (`purchase_orders` -> `subtotalOrderAmount`, `totalTaxAmount`, `totalShippingFee`, `totalOrderAmount`).

4. **Received Value:**

   $$
   \text{ReceivedQuantity}_{\text{Line}} = \sum \text{Quantity}_{\text{Receipt\_Line}}, \quad \text{Received Value} = \sum \left(\text{ReceivedQuantity}_{\text{Line}} \times \text{UnitPrice}_{\text{PO\_Line}}\right)
   $$

   * Accumulates received quantities across deliveries (`goods_receipt_lines`) for each PO line multiplied by the PO line unit price. In `FoDashboardEndpoints.cs`, `details` and `export` return `receivedQuantity` and `unitPrice` per line.

5. **Delivery Delay:**

   $$
   \text{Delay (days)} = \max\left(0,\; \text{Actual Delivery Date} - \text{Committed Delivery Date}\right)
   $$

   * If delivered on time or earlier than the committed date, delay days equal `0`.
   * `FoDashboardEndpoints.cs` does not currently have automated delay-day calculation from a committed date; undelivered quantities are tracked via `RemainingQuantity = Math.Max(0, OrderedQuantity - ReceivedQuantity)` and `missingQuantity`.

6. **Quotation Price Spread:**

   $$
   \text{Quotation Spread} = \text{GrandTotal}_{\max} - \text{GrandTotal}_{\min}
   $$

   * Calculated across valid quotations for the same purchase request (equals `0` if a request has 0 or 1 quotation).

### B. 5 Business Rules

1. **Tax and Shipping Allocation:** On a `PurchaseOrder`, `TaxAmount` and `ShippingFee` are stored at the order level and allocated proportionally to each line's subtotal share ($\text{LineSubtotal} / \text{PoSubtotal}$ when $\text{PoSubtotal} > 0$, or divided equally across lines if $\text{PoSubtotal} = 0$ and lines exist).
2. **Date Filtering by Month / Date Range:** By default, `toDate` is the current UTC date and `fromDate` is the 1st day of that month, filtered on the half-open interval $[\text{FromUtc}, \text{ToExclusiveUtc})$. For `PurchaseRequest`, it prioritizes the latest `AtUtc` timestamp with `ToStatus == RequestStatus.Submitted` in `RequestHistory` (falling back to `CreatedAtUtc`); for `PurchaseOrder` and the `orderAmountByDate` chart, it uses `CreatedAtUtc`.
3. **Handling Returned or Rejected Requests:** The status set includes `Rejected`, `Returned`, and `QuotationReturned`. `rejectedOrReturnedCount` counts non-soft-deleted requests (`!IsDeleted`) whose current status or status history (`RequestHistory.ToStatus`) falls into this group. `Draft` requests are excluded by default unless `status = Draft` is explicitly filtered.
4. **Calculation for Short / Partial Deliveries:** Computes `RemainingQuantity = Math.Max(0, OrderedQuantity - ReceivedQuantity)` per PO line from the sum of `GoodsReceiptLine` quantities; orders in `Ordered` or `PartiallyReceived` belong to the awaiting-delivery group (`awaitingDeliveryCount`), while `Received` or `Closed` belong to the fully-received group (`fullyReceivedCount`).
5. **Unquoted Requests:** Still included in request counts (`requestCount` and `unquotedRequestCount`), but **are not coerced to `0` monetary value** (returning `null` when no valid quotations exist in the filtered set).

---

## 3. Manual Calculation vs. Actual Database Data Verification Table

Verification data is taken from actual PostgreSQL tables (`public` schema, date `2026-12-15`, filter covering month `2026-12`):

| Indicator | Manual Value (from Actual DB Data) | Calculation Basis / Verification Notes |
| :--- | :---: | :--- |
| Total valid requests (`requestCount`) | **9** | 9 requests with `!IsDeleted` and `Status != Draft` (excluding 2 `IsDeleted = true` records and 1 `Draft` record), all with `Submitted` timestamp on `2026-12-15` |
| Unquoted requests (`unquotedRequestCount`) | **5** | 5 requests with 0 quotations; counted by quantity only, not coerced to `0` |
| Rejected / returned requests (`rejectedOrReturnedCount`) | **3** | Includes `fa4165ef` (`Rejected`), `887d899d` (`Closed` with historical `Returned`), and `0884d46f` (`NeedApproved` with historical `Returned`) |
| Total value of all quotations (`totalQuotedRequestAmount`) | **3,161,443.20** | Sum of `GrandTotal` across all 8 quotations on the 4 quoted requests (the 4 selected quotations via `SelectedQuotationId` total `1,515,681.60`) |
| Total quotation spread (`Max - Min` per request) | **130,080.00** | Req `14738556`: `45,200.00` + Req `b2e615da`: `26,280.00` + Req `887d899d`: `58,600.00` + Req `20da5fd7`: `0.00` |
| Ordered value — Goods subtotal (`subtotalOrderAmount`) | **1,143,060.00** | Matches total `Subtotal` of the 3 POs (`60.00 + 168,000.00 + 975,000.00`) and 6 `purchase_order_lines` |
| Tax on POs (`totalTaxAmount`) | **93,120.60** | Total `TaxAmount` across the 3 POs (`0.60 + 15,120.00 + 78,000.00`) |
| Shipping fee on POs (`totalShippingFee`) | **45,001.00** | Total `ShippingFee` across the 3 POs (`1.00 + 15,000.00 + 30,000.00`) |
| Total payable on POs (`totalOrderAmount`) | **1,281,181.60** | `1,143,060.00 + 93,120.60 + 45,001.00` |
| Ordered / Received / Missing qty (`missingQuantity`) | **156 / 156 / 0** | 100% of ordered quantity across the 3 POs was received across 6 receipts (`goods_receipts` / `goods_receipt_lines`) |
| Received goods value (`ReceivedQty * UnitPrice`) | **1,143,060.00** | Matches 100% of total `Subtotal` across the 3 POs (excluding tax/shipping) |
| Awaiting delivery / Fully received (`awaitingDeliveryCount` / `fullyReceivedCount`) | **0 / 3** | All 3 POs are in `Received` or `Closed` status; none are in `Ordered` or `PartiallyReceived` |

### Breakdown by Purchase Order (PO)

| PO (First 8 Chars) | Request Status | Ordered / Received / Missing Qty | Goods (`Subtotal`) | Tax (`TaxAmount`) | Shipping (`ShippingFee`) | Total (`GrandTotal`) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `06dff16b` | `Received` | `60 / 60 / 0` | `60.00` | `0.60` | `1.00` | `61.60` |
| `334e92a8` | `Received` | `36 / 36 / 0` | `168,000.00` | `15,120.00` | `15,000.00` | `198,120.00` |
| `31a0c1a6` | `Closed` | `60 / 60 / 0` | `975,000.00` | `78,000.00` | `30,000.00` | `1,083,000.00` |
| **Total** | — | **156 / 156 / 0** | **1,143,060.00** | **93,120.60** | **45,001.00** | **1,281,181.60** |