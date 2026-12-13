# Kiểm thử (`tests`)

**Phụ trách:** Mạnh (`QA-01` → `QA-04`).

## Cấu trúc thư mục
- [test-plan.md](test-plan.md) — Kế hoạch & kịch bản kiểm thử toàn bộ 6 chặng nghiệp vụ + các ca âm tính bắt buộc.
- [bug-log.md](bug-log.md) — Nhật ký lỗi ghi nhận bước tái hiện, kết quả mong đợi, kết quả thực tế và người phụ trách sửa.
- [deployment-verification.md](deployment-verification.md) — trạng thái kiểm chứng URL thật và bằng chứng cần thu trên Cloudflare Pages → Railway API → PostgreSQL.
- [PurchaseRequests.Tests/](PurchaseRequests.Tests/) — Bộ kiểm thử tự động xUnit (.NET 10) cho XSD/XML (`QA-01`) và API tích hợp (`BE-01`..`BE-05`).

## Cách chạy bộ kiểm thử tự động
Từ thư mục gốc repo:

```powershell
dotnet test tests/PurchaseRequests.Tests
```
