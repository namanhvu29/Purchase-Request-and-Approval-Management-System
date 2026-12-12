# Các trường hợp nhóm Sửa hoặc Bác bỏ gợi ý của AI

> Yêu cầu `[Đề]`: Báo cáo phải có **ít nhất 3 trường hợp** nhóm phát hiện AI gợi ý chưa đúng yêu cầu/bối cảnh và đã tự sửa hoặc bác bỏ.

| Mã | Ngày | Thành viên | Tình huống / Gợi ý ban đầu của AI | Lý do nhóm sửa hoặc bác bỏ | Cách xử lý cuối cùng của nhóm | Commit / Minh chứng |
| --- | --- | --- | --- | --- | --- | --- |
| **C1** | 10/12 | Mạnh | Có thể dùng `<xs:assert>` (XSD 1.1) để kiểm tra trực tiếp công thức `grandTotal = subtotal + taxAmount + shippingFee` ngay trong file `.xsd`. | Thư viện chuẩn `System.Xml.Schema.XmlSchemaSet` trong .NET 10 **chỉ hỗ trợ XSD 1.0** (sẽ báo lỗi schema nếu dùng `xs:assert` của XSD 1.1). | **Bác bỏ `xs:assert`**: giữ `quotation.xsd` thuần chuẩn XSD 1.0 (kiểm cấu trúc, kiểu dữ liệu, miền giá trị); tách phép kiểm tra toán học tổng tiền và kiểm tra DB sang tầng C# Business Validation ngay sau XSD. | `xml-samples/quotation.xsd` + `QuotationXsdValidationTests.cs` |
| **C2** | 11/12 | Trang | Initial AI-generated frontend used Vietnamese UI text, an `SSI-03` prefix in the title, `Demo` in the role label, and text-only navigation; a later suggested menu color was too dark. | The course UI needed English labels and clearer role/navigation presentation; Trang reviewed the screens. | Trang requested English text, the full project title, removal of `Demo`, icons, bold role labels, and a lighter menu/header color; then checked the result in the browser. | `AI-Usage/trang.md` P-04/P-05; `be9c361` |
| **C3** | *(Awaiting a documented case)* | — | No third correction/rejection with a recorded AI suggestion and human response is available yet. | Do not invent one merely to fill the rubric. | Record the next real case with prompt, rationale, verification, and commit. | — |

*(Tiếp tục bổ sung các ca thực tế trong quá trình làm `BE-02..05`, `FE-01..05`, `DB-01..05`, `QA-02..04`.)*
