# Phản ánh & Rút kinh nghiệm khi sử dụng AI (Reflection)

*(Hoàn thiện chi tiết vào ngày 19/12/2026 sau khi kết thúc toàn bộ kiểm thử E2E.)*

## 1. AI đã giúp tăng tốc ở điểm nào?
- *(Ghi nhận cụ thể theo từng giai đoạn: dựng khung tài liệu, tạo mẫu test, rà soát lỗ hổng bảo mật...)*

## 2. Rủi ro và sai sót thường gặp của AI trong dự án này
- Dễ tự suy diễn các quy tắc `[Chưa chốt]` thành quy tắc cứng (ví dụ: thêm nhiều phòng ban, tự thêm bước thanh toán/tồn kho, hoặc dùng `0` cho giá trị chưa có báo giá).
- Đôi khi gợi ý chuẩn không tương thích trực tiếp với thư viện chuẩn của `.NET 10` (như XSD 1.1) hoặc bỏ qua chi tiết reverse proxy / CORS header.

## 3. Quy tắc kiểm soát chất lượng của nhóm
- Mọi kết quả AI đưa ra đều phải qua kiểm chứng thực tế (`dotnet test`, `curl`, kiểm tra trình duyệt, tính tay đối chiếu báo cáo) và peer review qua Pull Request.

## 4. Phản ánh của Trang về frontend và tích hợp API

Claude giúp tôi dựng giao diện và nối API nhanh hơn. Tôi thấy dễ góp ý nhất khi làm từng màn, tự mở lên dùng thử rồi gửi ảnh chỗ cần sửa. Ví dụ, khi bấm Back từ trang chi tiết, tôi thấy hàng chờ mất bộ lọc. Sau khi Claude sửa, tôi tự thử lại ở cả Approver và Finance (P-23).

Với lỗi đổi danh mục, tôi nhờ Claude sửa để bản nháp giữ nguyên mặt hàng nếu lưu thất bại, rồi nhờ Codex chạy lại test (P-24). Còn khi kiểm tra Dashboard trên web thật, tôi tự đổi khoảng ngày và chụp Network để ghi lại lần gọi Railway trả về `200 OK` (P-34). [Nhật ký chi tiết của Trang](trang.md#6-phản-ánh)
