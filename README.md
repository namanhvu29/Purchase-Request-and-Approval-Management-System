# Purchase Request and Approval Management System (SSI-03)

Hệ thống quản lý đề xuất mua văn phòng phẩm cho một công ty nhỏ, trong phạm vi một phòng ban. Thời gian thực hiện: 08–20/12/2026.

## Công nghệ đã chốt

- Backend: ASP.NET Core 10 Web API
- Cơ sở dữ liệu: PostgreSQL
- Triển khai API và PostgreSQL: Railway
- Frontend: React + Vite, triển khai trên Cloudflare Pages

## Cấu trúc repo

- `backend/`: API, quy trình, phân quyền; Nam Anh phụ trách chính.
- `frontend/`: giao diện web và tích hợp API; Trang phụ trách chính.
- `docs/`: quyết định, hợp đồng API, sơ đồ và thứ tự bàn giao.
- `xml-samples/`: XSD, XML báo giá hợp lệ/sai; Mạnh phụ trách chính.
- `tests/`: kịch bản và minh chứng kiểm thử; Mạnh tổng hợp.
- `AI-Usage/`: minh chứng sử dụng AI của từng thành viên; Mạnh tổng hợp.

Xem [thứ tự triển khai](docs/implementation-order.md) trước khi bắt đầu. Chưa chốt cách triển khai ORM/migration; ghi quyết định vào `docs/decisions.md` trước khi áp dụng chung.

## Dùng thử bản đã triển khai

- Frontend: https://purchase-request-and-approval-management-system.pages.dev
- API: https://purchase-request-and-approval-management-system-production.up.railway.app

Mật khẩu chung cho mọi tài khoản demo: `abcd1234`

| Vai trò | Tên đăng nhập |
| --- | --- |
| Nhân viên đề xuất (REQUESTER) | `requester` |
| Người phê duyệt (APPROVER) | `approver` |
| Nhân viên mua hàng (BUYER) | `procurement` |
| Nhân viên tài chính (FINANCE) | `finance` |
| Quản trị hệ thống (ADMIN) | `admin` |
