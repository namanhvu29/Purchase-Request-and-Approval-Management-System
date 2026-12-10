# Nhật ký AI-Usage — Kiều Duy Mạnh (XML/XSD & QA)

| Ngày | Issue | Prompt tóm tắt (không chứa bí mật) | Gợi ý chính của AI | Đánh giá & Kiểm chứng của con người | Commit |
| --- | --- | --- | --- | --- | --- |
| 08/12 | `#17` (`QA-01`) | Phân tích repo GitHub và `SSI-03_Project_Brief.md`, đối chiếu các điểm `[Đề]`, `[Nhóm]` và `[Chưa chốt]`. | Liệt kê trạng thái repo, các điểm cần chốt sớm (framework FE, ORM, XML trùng, công thức báo cáo) và rủi ro bảo mật ở `BE-01`. | Tự đối chiếu lại từng mục trong `SSI-03_Project_Brief.md` và kiểm tra trực tiếp các file trên nhánh `feat/issue-1-backend-auth`. | *(Chuẩn bị trên nhánh `feat/issue-17-qa-01`)* |
| 10/12 | `#17` (`QA-01`) | Dựng bộ khung checklist, `AI-Usage`, dàn ý báo cáo, `quotation.xsd` (XSD 1.0), 3 mẫu XML và xUnit test cho XSD + `BE-01`. | Đề xuất cấu trúc XSD 1.0 (tách kiểm tra tổng tiền sang C# thay vì `xs:assert`), mẫu XML hợp lệ/sai, xUnit test dùng `XmlSchemaSet` (tắt DTD) và `WebApplicationFactory<Program>`. | Tự rà từng ràng buộc 7 nhóm trường trong `quotation.xsd`, chạy `dotnet test` xác thực 1 XML pass + 2 XML fail + toàn bộ test Auth `BE-01` pass. | *(Điền hash sau khi commit)* |
