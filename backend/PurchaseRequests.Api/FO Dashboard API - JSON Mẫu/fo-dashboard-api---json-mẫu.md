# Issue #15 (DB-04 Dashboard FO) — JSON Mẫu & Tin Nhắn Bàn Giao FE

## 1. Tin nhắn gửi thành viên Frontend

> Kiên đây, mình đã hoàn thiện bộ API tổng hợp cho Dashboard FO (DB-04 / Issue #15) để bạn nối giao diện nhé:
>
> * **API Tổng hợp (KPI + 2 biểu đồ + bảng danh mục):** `GET /api/dashboard/fo/summary?fromDate=2026-12-01&toDate=2026-12-15&categoryId=&supplierId=&status=`
> * **API Xem chi tiết:** `GET /api/dashboard/fo/details?fromDate=2026-12-01&toDate=2026-12-15&categoryId=&supplierId=&status=`
> * **API Xuất báo cáo (CSV UTF-8):** `GET /api/dashboard/fo/export?fromDate=2026-12-01&toDate=2026-12-15&categoryId=&supplierId=&status=`
>
> **Lưu ý quy tắc số liệu:**
>
> * Đề xuất chưa có báo giá vẫn tính vào số lượng (`requestCount`, `unquotedRequestCount`), nhưng phần giá trị tiền chưa xác định sẽ giữ là `null` (không ép thành `0`).
> * Các chỉ số tiền tệ đã bao gồm phân bổ thuế và phí vận chuyển theo từng dòng / đơn hàng.

---

## 2. JSON mẫu phản hồi từ `GET /api/dashboard/fo/summary`

```json
{
  "filter": {
    "fromDate": "2026-12-01",
    "toDate": "2026-12-15",
    "categoryId": null,
    "supplierId": null,
    "status": null
  },
  "kpis": {
    "requestCount": 14,
    "unquotedRequestCount": 2,
    "rejectedOrReturnedCount": 1,
    "totalQuotedRequestAmount": 120000000.00,
    "subtotalOrderAmount": 180000000.00,
    "totalTaxAmount": 3500000.00,
    "totalShippingFee": 2000000.00,
    "totalOrderAmount": 185500000.00,
    "awaitingDeliveryCount": 3,
    "fullyReceivedCount": 7,
    "missingQuantity": 18
  },
  "charts": {
    "orderAmountByDate": [
      {
        "date": "2026-12-15",
        "subtotalAmount": 180000000.00,
        "taxAmount": 3500000.00,
        "shippingFee": 2000000.00,
        "amount": 185500000.00,
        "orderCount": 10
      }
    ],
    "requestsByStatus": [
      {
        "status": "Submitted",
        "count": 4,
        "unquotedCount": 2,
        "amount": null
      },
      {
        "status": "Received",
        "count": 3,
        "unquotedCount": 0,
        "amount": 95000000.00
      }
    ]
  },
  "categorySummary": [
    {
      "categoryId": 1,
      "categoryCode": "STATIONERY",
      "categoryName": "Stationery",
      "requestCount": 5,
      "awaitingDeliveryOrderCount": 1,
      "orderCount": 4,
      "quantity": 120,
      "missingQuantity": 6,
      "subtotalAmount": 50000000.00,
      "taxAmount": 2500000.00,
      "shippingFee": 1500000.00,
      "amount": 54000000.00
    },
    {
      "categoryId": 2,
      "categoryCode": "UNCATEGORIZED",
      "categoryName": "Uncategorized",
      "requestCount": 0,
      "awaitingDeliveryOrderCount": 0,
      "orderCount": 0,
      "quantity": 0,
      "missingQuantity": 0,
      "subtotalAmount": 0.00,
      "taxAmount": 0.00,
      "shippingFee": 0.00,
      "amount": 0.00
    }
  ]
}

```

---

## 3. JSON mẫu phản hồi từ `GET /api/dashboard/fo/details`

```json
{
  "filter": {
    "fromDate": "2026-12-01",
    "toDate": "2026-12-15",
    "categoryId": null,
    "supplierId": null,
    "status": null
  },
  "totalRows": 1,
  "items": [
    {
      "purchaseOrderId": 101,
      "poNo": "PO-SEED-PARTIAL-01",
      "status": "PartiallyReceived",
      "orderedAt": "2026-12-15T02:00:00Z",
      "supplierId": 1,
      "supplierName": "Sample Supplier A",
      "categoryId": 1,
      "categoryCode": "STATIONERY",
      "categoryName": "Stationery",
      "itemName": "A4 Printing Paper 80gsm",
      "orderedQuantity": 10,
      "receivedQuantity": 4,
      "remainingQuantity": 6,
      "unitPrice": 50000.00,
      "subtotalAmount": 500000.00,
      "taxAmount": 0.00,
      "shippingFee": 0.00,
      "lineAmount": 500000.00
    }
  ]
}

```