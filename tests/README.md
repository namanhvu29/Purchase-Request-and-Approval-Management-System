# Kiểm thử (`tests`)

**Phụ trách:** Mạnh (`QA-01` → `QA-04`).

## Cấu trúc thư mục
- [test-plan.md](test-plan.md) — Kế hoạch & kịch bản kiểm thử toàn bộ 6 chặng nghiệp vụ + các ca âm tính bắt buộc.
- [bug-log.md](bug-log.md) — Nhật ký lỗi ghi nhận bước tái hiện, kết quả mong đợi, kết quả thực tế và người phụ trách sửa.
- [deployment-verification.md](deployment-verification.md) — Trạng thái kiểm chứng URL thật và bằng chứng cần thu trên Cloudflare Pages → Railway API → PostgreSQL.
- [PurchaseRequests.Tests/](PurchaseRequests.Tests/) — Bộ kiểm thử tự động xUnit (.NET 10) cho XSD/XML (`QA-01`, `QA-03`) và API tích hợp (`BE-01`..`BE-05`).
- [smoke-test-api.ps1](smoke-test-api.ps1) — Script PowerShell kiểm thử lặp lại được cho API đã triển khai (Railway hoặc local): kiểm tra `/health`, đăng nhập 5 vai trò, phân quyền `401`/`403` và vòng đời đọc/ghi PostgreSQL.
- [e2e-verify-deployed.ps1](e2e-verify-deployed.ps1) — Script kiểm thử E2E toàn luồng trên Railway + Cloudflare Pages (đề xuất, trả lại, XML/XSD hợp lệ & sai, ngân sách, PO, nhận thiếu/đủ, bàn giao, đóng `Closed`, Dashboard & export CSV).

## Cách chạy bộ kiểm thử tự động
Từ thư mục gốc repo:

```powershell
dotnet test tests/PurchaseRequests.Tests
```

## Cách chạy Smoke Test lên Railway / API công khai

```powershell
.\tests\smoke-test-api.ps1 -BaseUrl "https://<railway-domain>.up.railway.app" -DemoPassword "<mat-khau-demo>"
```
