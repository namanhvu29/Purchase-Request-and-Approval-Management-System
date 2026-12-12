# Bản đồ đóng góp & Xác nhận nhóm (Contribution Map)

## 1. Phân công & Đóng góp thực tế

| Thành viên | Vai trò chính | Các Issue phụ trách | Đóng góp chính (Code / Tài liệu / Kiểm thử) | Tỷ lệ / Ghi chú | Xác nhận |
| --- | --- | --- | --- | --- | --- |
| **Vũ Nam Anh** (`namanhvu29`) | Backend & workflow | `BE-01`..`BE-05` (`#1`, `#3`–`#6`) | Issues #1 and #3 completed: JWT authentication, role policies, request CRUD, need-approval flow, migration, and tests (`f449861`, `7568f62`); PO and receiving are future work | AI assistance and human verification detailed in `logs/namanh.md`; final share pending | [ ] |
| **Huyền Trang** (`huyentrang2511`) | Frontend & Tích hợp | `FE-01`..`FE-05` (`#7`–`#11`) | Giao diện web theo 5 vai trò, tích hợp API, dashboard, Cloudflare Pages | *(Cập nhật cuối kỳ)* | [ ] |
| **Kiên** (`tkien2910-lgtm`) | Database, Ngân sách & Báo cáo | `DB-01`..`DB-05` (`#12`–`#16`) | ERD, PostgreSQL Railway, migrations/seed, ngân sách/hạn mức, API báo cáo & đối chiếu tay | *(Cập nhật cuối kỳ)* | [ ] |
| **Kiều Duy Mạnh** (`ManhKieuDuy`) | XML/XSD, QA, Triển khai & Hồ sơ | `QA-01`..`QA-05` (`#17`–`#21`) | XSD/XML mẫu, tích hợp validate XSD, test API/E2E, phối hợp deploy, báo cáo, `AI-Usage`, video, slide | *(Cập nhật cuối kỳ)* | [ ] |

---

## 2. Bản đồ vai trò của AI vs Con người

- **Con người quyết định:** Phạm vi bài toán, quy tắc nghiệp vụ `[Nhóm]`, duyệt kiến trúc/ERD, cấu hình bí mật & môi trường thật, rà soát code/PR, kiểm chứng tính đúng đắn số liệu và chịu trách nhiệm bảo vệ.
- **AI hỗ trợ:** Sinh bản thảo code/tài liệu mẫu, gợi ý test case, kiểm tra nhanh lỗi cú pháp/bảo mật tiềm ẩn, hỗ trợ định dạng báo cáo.
