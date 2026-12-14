# Minh chứng sử dụng AI (`AI-Usage`)

Thư mục này lưu toàn bộ minh chứng sử dụng AI của nhóm SSI-03 (chiếm **1,00 / 10 điểm** theo rubric).

## Cấu trúc 7 thành phần bắt buộc
1. [01-tools-and-timeline.md](01-tools-and-timeline.md) — Danh sách công cụ AI & dòng thời gian tiến độ.
2. `logs/<thanh-vien>.md` — Nhật ký prompt đầy đủ, đánh giá đầu ra AI & kiểm chứng của con người:
   - [logs/namanh.md](logs/namanh.md)
   - [trang.md](trang.md) (và [logs/trang.md](logs/trang.md))
   - [logs/kien.md](logs/kien.md)
   - [logs/manh.md](logs/manh.md)
3. [02-contribution-map.md](02-contribution-map.md) — Bản đồ đóng góp & xác nhận của cả nhóm.
4. [03-ai-corrections.md](03-ai-corrections.md) — Tổng hợp **tối thiểu 3 trường hợp** nhóm sửa hoặc bác bỏ gợi ý của AI.
5. [04-reflection.md](04-reflection.md) — Phản ánh, bài học và giới hạn khi dùng AI.

## Quy ước ghi log hằng ngày
- Mỗi thành viên tự cập nhật file trong `logs/` sau mỗi ngày làm việc để tránh xung đột Git và không dồn việc vào ngày 19/12.
- **NGHIÊM CẤM** đưa mật khẩu, JWT Signing Key, chuỗi kết nối PostgreSQL, token thật hoặc dữ liệu cá nhân vào prompt hoặc file log.
- Mọi mã nguồn/tài liệu do AI hỗ trợ đều phải ghi rõ **cách tự kiểm chứng** (`dotnet build`, `dotnet test`, `curl`, kiểm tra trình duyệt, đối chiếu tính tay...) và **mã commit** liên quan.
