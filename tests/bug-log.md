# Nhật ký Lỗi (`bug-log.md`)

Mỗi lỗi phát hiện trong quá trình kiểm thử phải ghi đủ: bước tái hiện, kết quả mong đợi, kết quả thực tế, mức độ và người phụ trách sửa.

| Mã lỗi | Ngày | Môi trường | Bước tái hiện | Kết quả mong đợi | Kết quả thực tế | Mức độ | Phụ trách sửa | Trạng thái |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BUG-001 | 13/12 | Windows (.NET 10) | Chạy `dotnet test tests/PurchaseRequests.Tests` trên Windows | 22/22 test pass và xóa file SQLite tạm sạch sẽ | 6 test trong `RequestApiTests`, `QuotationApiTests`, `OrderFlowTests` fail ở `RequestApiFactory.Dispose()` (`IOException` do SQLite pool giữ lock file `.db` trên Windows) | Trung bình | Nam Anh / Mạnh | Đang mở (đã khắc phục ở `XmlTestApiFactory` bằng `SqliteConnection.ClearAllPools()`, chờ áp dụng cho `RequestApiFactory`) |
