# Thứ tự triển khai và bàn giao

**Phạm vi:** SSI-03, một phòng ban, mua văn phòng phẩm; 08–20/12/2026. Chủ phụ trách: Nam Anh (backend), Trang (frontend), Kiên (database/ngân sách/báo cáo), Mạnh (XML/XSD/kiểm thử/triển khai/hồ sơ).

## Bước 1 — 08/12: khóa phần dùng chung

1. Nam Anh và Kiên thống nhất ERD, các trạng thái, quyền 5 vai trò, quy tắc duyệt và dữ liệu mẫu. Kiên ghi sơ đồ; Nam Anh ghi chuyển trạng thái.
2. Nam Anh viết hợp đồng API đầu tiên (đăng nhập, đề xuất, dòng hàng, duyệt); Trang kiểm tra dữ liệu đầu vào/đầu ra đủ để làm màn hình; Kiên kiểm tra dữ liệu có thể lưu. Ghi vào `api-contract.md`.
3. Trang dựng khung frontend và màn hình mẫu theo hợp đồng; Mạnh dựng checklist, khuôn XML/XSD và kịch bản kiểm thử. Hai việc này không cần đợi API chạy.
4. Cả nhóm ghi quyết định chưa chốt vào `decisions.md`. Không tự biến một đề xuất thành quy tắc đã chốt.

**Bàn giao cuối ngày:** ERD bản đầu, danh sách trạng thái/quyền, hợp đồng API bản đầu, cấu trúc hai ứng dụng và checklist.

## Bước 2 — 09–10/12: nền tảng và đề xuất

- Kiên tạo PostgreSQL Railway, migration đầu, seed một phòng ban và 5 vai trò; bàn giao cách chạy DB và tên biến môi trường cho Nam Anh.
- Nam Anh làm đăng nhập/phân quyền, bản nháp và dòng đề xuất. Bàn giao Swagger, tài khoản demo và ví dụ request/response cho Trang, Mạnh.
- Trang làm đăng nhập, bố cục, danh sách/form/chi tiết đề xuất; nối API ngay khi endpoint tương ứng chạy.
- Mạnh hoàn thành XSD đầu, 1 XML hợp lệ, 2 XML sai và bộ test API ban đầu.

**Điều kiện chuyển bước:** tạo bản nháp → sửa → gửi được qua API; frontend đã gọi được ít nhất luồng này.

## Bước 3 — 11–13/12: duyệt nhu cầu, báo giá, ngân sách

- Nam Anh làm gửi/duyệt/trả lại/từ chối/gửi lại và lịch sử; sau đó API nhà cung cấp, 2–3 báo giá, so sánh và duyệt báo giá.
- Kiên làm ngân sách tháng và bước kế toán xác nhận trước khi duyệt báo giá; phối hợp Nam Anh để việc duyệt và cập nhật ngân sách nhất quán. Hạn mức Approver đã được bỏ theo quyết định 15/12.
- Trang nối hàng chờ duyệt, lịch sử, màn hình báo giá và bảng so sánh.
- Mạnh kiểm thử quyền/trạng thái; cùng Nam Anh, Kiên triển khai API + DB Railway trước cuối 12/12; tích hợp kiểm tra XSD trước khi lưu XML.

**Điều kiện chuyển bước:** từ đề xuất đã duyệt đến báo giá được chọn, có xác nhận ngân sách; URL API triển khai hoạt động.

## Bước 4 — 14–16/12: PO, nhận hàng, đóng quy trình

- Nam Anh tạo một PO từ báo giá được chọn; nhận nhiều đợt, đối chiếu đúng mặt hàng, số lượng trên PO và số lượng đã duyệt; chỉ đóng khi đủ hàng và ký bàn giao.
- Kiên bảo đảm lưu PO/biên nhận nhất quán và tạo dữ liệu mẫu giao đủ/giao thiếu.
- Trang nối giao diện PO, nhận hàng, bàn giao.
- Mạnh kiểm thử XML, ngân sách, PO, nhận thiếu và toàn luồng trên API đã triển khai.

**Điều kiện chuyển bước:** chạy được cả trường hợp nhận đủ và nhận thiếu; nhận thiếu chỉ ghi sai lệch, chưa đóng quy trình.

## Bước 5 — 16–18/12: báo cáo và tích hợp đầu cuối

- Kiên làm API tổng hợp, công thức, lọc và xuất báo cáo; đối chiếu số liệu mẫu bằng tính tay.
- Trang làm KPI, bảng, hai loại biểu đồ, bộ lọc và xem chi tiết; triển khai Cloudflare Pages trước cuối 17/12.
- Nam Anh hoàn thiện Swagger, lỗi API, tìm kiếm/lọc/sắp xếp/phân trang và sửa lỗi nghiệp vụ.
- Mạnh kiểm thử từ Cloudflare Pages → Railway API → PostgreSQL, lưu minh chứng và trả lỗi cho đúng người sửa.

**Điều kiện chuyển bước:** đến 18/12 demo được một luồng hoàn chỉnh trên các URL đã triển khai, kèm XML và báo cáo.

## Bước 6 — 19–20/12: hồ sơ và nộp

- Mỗi người viết phần mình, cung cấp ảnh/đoạn demo, minh chứng AI và tự kiểm tra phần được giao.
- Mạnh tổng hợp báo cáo, video, slide, bảng đóng góp và bộ hồ sơ; cả nhóm diễn tập, kiểm tra URL và tài khoản demo.
- Ngày 20/12 chỉ sửa lỗi chặn demo hoặc thiếu hồ sơ; không bắt đầu chức năng mới.

## Quy tắc bàn giao ngắn

Mỗi phần việc hoàn thành phải có: mã đã đẩy lên repo, cách chạy/thử, dữ liệu mẫu nếu cần, đường dẫn API hoặc màn hình liên quan, và một dòng mô tả điều đã kiểm tra. Người nhận xác nhận đã dùng được trước khi chuyển issue sang Done.
