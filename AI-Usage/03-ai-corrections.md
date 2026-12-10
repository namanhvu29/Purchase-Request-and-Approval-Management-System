# Các trường hợp nhóm Sửa hoặc Bác bỏ gợi ý của AI

> Yêu cầu `[Đề]`: Báo cáo phải có **ít nhất 3 trường hợp** nhóm phát hiện AI gợi ý chưa đúng yêu cầu/bối cảnh và đã tự sửa hoặc bác bỏ.

| Mã | Ngày | Thành viên | Tình huống / Gợi ý ban đầu của AI | Lý do nhóm sửa hoặc bác bỏ | Cách xử lý cuối cùng của nhóm | Commit / Minh chứng |
| --- | --- | --- | --- | --- | --- | --- |
| **C1** | 10/12 | Mạnh | Có thể dùng `<xs:assert>` (XSD 1.1) để kiểm tra trực tiếp công thức `grandTotal = subtotal + taxAmount + shippingFee` ngay trong file `.xsd`. | Thư viện chuẩn `System.Xml.Schema.XmlSchemaSet` trong .NET 10 **chỉ hỗ trợ XSD 1.0** (sẽ báo lỗi schema nếu dùng `xs:assert` của XSD 1.1). | **Bác bỏ `xs:assert`**: giữ `quotation.xsd` thuần chuẩn XSD 1.0 (kiểm cấu trúc, kiểu dữ liệu, miền giá trị); tách phép kiểm tra toán học tổng tiền và kiểm tra DB sang tầng C# Business Validation ngay sau XSD. | `xml-samples/quotation.xsd` + `QuotationXsdValidationTests.cs` |
| **C2** | *(Chờ điền)* | *(Nam Anh / Kiên / Trang)* | *(Ví dụ: AI thêm trường "giá dự kiến" vào form tạo đề xuất hoặc cho phép 1 báo giá)* | *(Đối chiếu quy tắc `[Nhóm]` trong `SSI-03_Project_Brief.md`: cấm thêm giá dự kiến, bắt buộc 2–3 báo giá)* | *(Ghi lại cách nhóm đã sửa)* | *(Link commit/PR)* |
| **C3** | *(Chờ điền)* | *(Nam Anh / Kiên / Trang)* | *(Ví dụ: đặt JSON body cho request `DELETE` hoặc tự tạo nhiều phòng ban)* | *(Ghi rõ lý do kỹ thuật hoặc nghiệp vụ)* | *(Ghi lại cách nhóm đã sửa)* | *(Link commit/PR)* |

*(Tiếp tục bổ sung các ca thực tế trong quá trình làm `BE-02..05`, `FE-01..05`, `DB-01..05`, `QA-02..04`.)*
