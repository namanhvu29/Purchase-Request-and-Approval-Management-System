# Nhật ký Lỗi (`bug-log.md`)

Mỗi lỗi phát hiện trong quá trình kiểm thử phải ghi đủ: bước tái hiện, kết quả mong đợi, kết quả thực tế, mức độ và người phụ trách sửa.

| Mã lỗi | Ngày | Môi trường | Bước tái hiện | Kết quả mong đợi | Kết quả thực tế | Mức độ | Phụ trách sửa | Trạng thái |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BE05-01 | 13/12/2026 | API cục bộ, SQLite test | Gọi `GET /api/requests?page=abc` với Bearer token | `400 application/problem+json` | `500` trước khi sửa | Trung bình | Nam Anh | Đã sửa: exception handler giữ mã của `BadHttpRequestException`; test `RequestList_SearchSortAndPage_StayWithinVisibleRequests` đạt |
| BE05-02 | 13/12/2026 | API cục bộ, SQLite test | Tạo đề xuất `Draft`; dùng token Approver gọi `/api/requests/{id}/quotations/compare`, hoặc token Procurement gọi `/quotations` | `404`, cùng quy tắc ẩn bản nháp như `GET /api/requests/{id}` | `200`; endpoint compare lộ `status` và `version` | Cao | Nam Anh | Đã sửa: dùng `RequestEndpoints.CanView`; test `QuoteApproval_RequiresTwoQuotesFinanceCheckAndFinanceDecision` bao phủ quyền xem |
| BUG-001 | 13/12 | Windows (.NET 10) | Chạy `dotnet test tests/PurchaseRequests.Tests` trên Windows | 22/22 test pass và xóa file SQLite tạm sạch sẽ | 6 test trong `RequestApiTests`, `QuotationApiTests`, `OrderFlowTests` fail ở `RequestApiFactory.Dispose()` (`IOException` do SQLite pool giữ lock file `.db` trên Windows) | Trung bình | Nam Anh / Mạnh | Đang mở (đã khắc phục ở `XmlTestApiFactory` bằng `SqliteConnection.ClearAllPools()`, chờ áp dụng cho `RequestApiFactory`) |
