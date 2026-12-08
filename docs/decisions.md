# Quyết định của nhóm

Ghi ngày, người thống nhất và lựa chọn cuối cùng. Không viết giả định thành quyết định.

## Đã thống nhất

- 08/12/2026: phạm vi một phòng ban, mua văn phòng phẩm cho công ty nhỏ.
- Backend ASP.NET Core 10 Web API; database PostgreSQL; API + DB trên Railway; frontend web trên Cloudflare Pages.
- Một cấp duyệt; người duyệt nhu cầu cũng duyệt báo giá; kế toán xác nhận ngân sách tháng trước khi duyệt báo giá.
- Bắt buộc 2–3 báo giá; ưu tiên giá; nhận thiếu đúng mặt hàng thì ghi sai lệch, chỉ đóng khi đủ hàng và ký bàn giao.

## Cần chốt trước khi code phần liên quan

- Framework frontend.
- Cách xác thực, ORM/migration và cách cấu hình môi trường.
- Danh sách trạng thái và điều kiện chuyển; quyền chi tiết 5 vai trò.
- Cách tính hạn mức/ngân sách tháng, số liệu mẫu và quy tắc khi vượt hạn mức/thiếu ngân sách.
- Cấu trúc XML báo giá, phiên bản XSD và thông báo lỗi.
- Công thức báo cáo chi tiết: thuế/phí giao, mốc thời gian, bản ghi bị trả lại/từ chối, giao thiếu.
