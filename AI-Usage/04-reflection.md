# Phản ánh & Rút kinh nghiệm khi sử dụng AI (Reflection)

*(Hoàn thiện chi tiết vào ngày 19/12/2026 sau khi kết thúc toàn bộ kiểm thử E2E.)*

## 1. AI đã giúp tăng tốc ở điểm nào?
- *(Ghi nhận cụ thể theo từng giai đoạn: dựng khung tài liệu, tạo mẫu test, rà soát lỗ hổng bảo mật...)*

## 2. Rủi ro và sai sót thường gặp của AI trong dự án này
- Dễ tự suy diễn các quy tắc `[Chưa chốt]` thành quy tắc cứng (ví dụ: thêm nhiều phòng ban, tự thêm bước thanh toán/tồn kho, hoặc dùng `0` cho giá trị chưa có báo giá).
- Đôi khi gợi ý chuẩn không tương thích trực tiếp với thư viện chuẩn của `.NET 10` (như XSD 1.1) hoặc bỏ qua chi tiết reverse proxy / CORS header.

## 3. Quy tắc kiểm soát chất lượng của nhóm
- Mọi kết quả AI đưa ra đều phải qua kiểm chứng thực tế (`dotnet test`, `curl`, kiểm tra trình duyệt, tính tay đối chiếu báo cáo) và peer review qua Pull Request.
