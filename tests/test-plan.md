# Kế hoạch Kiểm thử Hệ thống SSI-03 (`test-plan.md`)

Tài liệu bao phủ kiểm thử từ mức API/XSD đến kiểm thử đầu cuối (E2E) trên Cloudflare Pages → Railway API → PostgreSQL.

---

## 1. Phạm vi & Nguyên tắc kiểm thử
- Mọi ca kiểm thử đều bám sát các quy tắc `[Đề]` và `[Nhóm]` trong `SSI-03_Project_Brief.md`.
- Ưu tiên **các ca âm tính (Negative Cases)** để chứng minh hệ thống chặn đúng thao tác trái quyền và sai nghiệp vụ.

---

## 2. Danh sách Kịch bản Kiểm thử theo Giai đoạn

### Chặng 1 — Xác thực & Phân quyền 5 vai trò (`BE-01` / `QA-02`)
| Mã TC | Mô tả kịch bản | Kết quả mong đợi | Trạng thái |
| --- | --- | --- | --- |
| TC-AUTH-01 | `GET /health` không cần token | `200 OK`, `{"status":"ok"}` | Đã tự động hóa (`AuthApiTests`) |
| TC-AUTH-02 | `POST /api/auth/login` với đủ 5 vai trò hợp lệ | `200 OK`, trả JWT Bearer & đúng role | Đã tự động hóa (`AuthApiTests`) |
| TC-AUTH-03 | `POST /api/auth/login` sai mật khẩu hoặc user không tồn tại | `401 Unauthorized` (`ProblemDetails`), không lộ tên user tồn tại | Đã tự động hóa (`AuthApiTests`) |
| TC-AUTH-04 | `GET /api/auth/me` không có token / token giả | `401 Unauthorized` | Đã tự động hóa (`AuthApiTests`) |
| TC-AUTH-05 | `GET /api/admin/access-check` bằng `Administrator` vs 4 vai trò còn lại | Admin: `200 OK`; 4 vai trò khác: `403 Forbidden` | Đã tự động hóa (`AuthApiTests`) |

### Chặng 2 — Đề xuất mua sắm & Phê duyệt nhu cầu (`BE-02` / `QA-02`)
| Mã TC | Mô tả kịch bản | Kết quả mong đợi | Trạng thái |
| --- | --- | --- | --- |
| TC-REQ-01 | Tạo `Draft`, thêm/sửa/xóa dòng hàng (chỉ tên hàng, số lượng, lý do; không có giá dự kiến) | Thành công; sửa/xóa được khi ở `Draft` | Đã kiểm tra tạo/thêm/sửa (`RequestApiTests`); xóa dòng chưa có test riêng |
| TC-REQ-02 | Gửi đề xuất không có dòng hàng nào | Bị chặn (`400`/`409`) | Đã tự động hóa (`RequestApiTests`) |
| TC-REQ-03 | Cố sửa/xóa đề xuất sau khi đã `Submitted` | Bị chặn (`409 Conflict` / `403`) | Đã kiểm tra sửa (`RequestApiTests`); xóa sau gửi chưa có test riêng |
| TC-REQ-04 | `Approver` trả lại (`Returned`) → người lập sửa & gửi lại (`Submitted`) | Chuyển trạng thái đúng, lưu đủ `HistoryEvent` | Đã tự động hóa (`RequestApiTests`) |
| TC-REQ-05 | `Approver` từ chối (`Rejected`) → cố mở lại hoặc sửa | Bị chặn, không mở lại được | Đã kiểm tra cố gửi lại (`RequestApiTests`); sửa sau từ chối chưa có test riêng |
| TC-REQ-06 | `Approver` cố tự duyệt đề xuất do chính mình tạo | Bị chặn (`403`/`409`) | Đã tự động hóa (`RequestApiTests`) |

### Chặng 3 — Báo giá, XML/XSD và Ngân sách (`BE-03` / `DB-02` / `QA-01`, `QA-03`)
| Mã TC | Mô tả kịch bản | Kết quả mong đợi | Trạng thái |
| --- | --- | --- | --- |
| TC-XML-01 | Validate `quotation-valid.xml` qua `quotation.xsd` | Hợp lệ, 0 lỗi | Đã tự động hóa (`QuotationXsdValidationTests`) |
| TC-XML-02 | Validate `quotation-invalid-missing-fields.xml` & `quotation-invalid-constraints.xml` | Bị chặn ở tầng XSD, trả thông báo lỗi cụ thể dòng/cột | Đã tự động hóa (`QuotationXsdValidationTests`) |
| TC-XML-03 | Gửi XML chứa `<!DOCTYPE ...>` (XXE) | Bị chặn ngay bởi `DtdProcessing.Prohibit` | Đã tự động hóa (`QuotationXsdValidationTests`) |
| TC-XML-04 | Import XML sai (2 mẫu sai, XXE, sai tổng tiền) lên API khi đã có DB | Bị chặn `400 ProblemDetails` trước khi ghi DB, **0 bản ghi nào bị lưu dở dang**, `version` không đổi | Đã tự động hóa (`QuotationXmlApiTests`) |
| TC-XML-05 | Import `quotation-valid.xml` → `201` rồi Export XML → `200` và validate lại qua `quotation.xsd` | Lưu DB thành công và XML xuất ra pass `quotation.xsd` (0 lỗi) | Đã tự động hóa (`QuotationXmlApiTests`) |
| TC-QUO-01 | PO gửi hoặc Finance duyệt khi mới có 0 hoặc 1 báo giá | Bị chặn (bắt buộc 2–3 báo giá) | Đã tự động hóa ca 1 báo giá (`QuotationApiTests`); ca 0 báo giá chưa có test riêng |
| TC-QUO-02 | Finance duyệt báo giá khi chưa xác nhận ngân sách tháng hoặc báo giá vượt số dư | Bị chặn hoặc trả báo giá về Procurement | Đã tự động hóa trong `QuotationApiTests` |
| TC-QUO-03 | Người không có quyền không đọc được báo giá hoặc so sánh của đề xuất chưa duyệt nhu cầu | `404`, không lộ trạng thái/phiên bản | Đã tự động hóa (`QuotationApiTests`, BE05-02) |
| TC-QUO-04 | PO chưa gửi báo giá; Finance gọi kiểm tra hoặc duyệt | Bị chặn; Finance chưa thấy đề xuất trong danh sách | Đã tự động hóa (`QuotationApiTests`) |

### Chặng 4 — PO, Nhận hàng nhiều đợt & Bàn giao (`BE-04` / `DB-03` / `QA-03`, `QA-04`)
| Mã TC | Mô tả kịch bản | Kết quả mong đợi | Trạng thái |
| --- | --- | --- | --- |
| TC-PO-01 | Tạo PO thứ 2 cho cùng 1 đề xuất đã có PO | Bị chặn (tối đa 1 PO / đề xuất) | Đã tự động hóa (`OrderFlowTests`) |
| TC-REC-01 | Nhận hàng sai mặt hàng hoặc số lượng vượt PO / số lượng duyệt | Bị chặn | Đã tự động hóa, gồm tổng vượt qua nhiều đợt (`OrderFlowTests`) |
| TC-REC-02 | Nhận thiếu đúng mặt hàng (đợt 1) → cố đóng quy trình | Ghi nhận `PartiallyReceived` + sai lệch; **cấm đóng** | Đã tự động hóa (`OrderFlowTests`) |
| TC-REC-03 | Nhận đủ (đợt 2) → ký bàn giao & chuyển chứng từ | Chuyển `Received` → `Closed` | Đã tự động hóa (`OrderFlowTests`) |

### Chặng 5 — Dashboard, Báo cáo & Triển khai E2E (`DB-04`, `FE-04`, `QA-04`)
| Mã TC | Mô tả kịch bản | Kết quả mong đợi | Trạng thái |
| --- | --- | --- | --- |
| TC-RPT-01 | Đề xuất chưa có báo giá trên Dashboard | Đếm vào *số lượng*, giá trị tiền **không quy về `0`** | Chờ `DB-04` |
| TC-RPT-02 | Đối chiếu 6 công thức báo cáo với bảng tính tay trên dữ liệu seed | Khớp 100% | Chờ `DB-05` |
| TC-E2E-01 | Toàn luồng trên URL thật: Cloudflare Pages → Railway API → PostgreSQL | Chạy xuyên suốt, Network tab gọi URL Railway thật | Đã kiểm chứng trên Railway & Pages (`e2e-verify-deployed.ps1` — 17/17 Passed, Request `887d899d-0bec-410f-a0c2-71de3d813466` đạt `Closed`) |
