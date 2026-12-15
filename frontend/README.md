# Frontend

Trang phụ trách chính. Dựng giao diện theo 5 vai trò và hợp đồng API trong `docs/api-contract.md`.

**Công nghệ (chờ nhóm xác nhận tại `docs/decisions.md`):** React 19 + TypeScript, Vite, React Router. Build ra file tĩnh trong `dist/` để triển khai lên Cloudflare Pages.

## Chạy tại máy cá nhân

Cần Node.js 20.19+ hoặc 22.12+. Từ thư mục `frontend/`:

```bash
npm install
npm run dev
```

Mở http://localhost:5173. Khi chạy bằng `npm run dev`, Vite chuyển `/api` và `/health` sang backend ở `http://localhost:5080`, nên cần chạy backend trước (xem `backend/README.md`) và không cần cấu hình CORS. Đăng nhập bằng một trong năm tài khoản demo: `requester`, `approver`, `procurementofficer`, `financeofficer`, `administrator`, với mật khẩu demo đã đặt khi chạy backend.

## Cấu hình khi triển khai

Sao chép `.env.example` thành `.env` (không commit) hoặc khai báo biến trên Cloudflare Pages:

- `VITE_API_BASE_URL`: public HTTPS origin of the Railway API, for example `https://your-api.up.railway.app` (replace with the actual domain; no `/api` path). Set this in Cloudflare Pages for Production and Preview builds as applicable, then redeploy. Vite embeds the value during build; changing it later requires another build. A missing or relative value produces a configuration error when the frontend calls the API.

The backend already allows the main Pages origin and local Vite origin. On Railway, set `ALLOWED_ORIGINS` to any additional exact origin (for example a custom domain or a stable Preview domain); separate multiple origins with commas. JWT Bearer requests use the `Authorization` header, not cookies.

- Lệnh build: `npm run build`; thư mục kết quả: `dist`; Root directory trên Pages: `frontend`.
- Biến được ghép vào bản build, nên đổi `VITE_API_BASE_URL` thì phải build lại.

Các bước đầy đủ, cách mở trực tiếp đường dẫn như `/finance/receipts` và cách kiểm tra sau khi deploy: `docs/cloudflare-pages-deploy.md`.

## Cấu trúc

- `src/api/client.ts`: gọi API, gắn token Bearer, đọc lỗi `problem+json`.
- `src/auth/`: đăng nhập, lưu phiên trong `sessionStorage`, chặn route theo vai trò.
- `src/auth/roles.ts`: danh sách vai trò, đường dẫn khu vực và menu của từng vai trò.
- `src/layout/AppLayout.tsx`: thanh trên và menu bên trái.
- `src/pages/`: trang đăng nhập, 403, 404 và màn hình giữ chỗ.

## Điều hướng theo vai trò

Sau khi đăng nhập, người dùng được chuyển tới khu vực của vai trò mình: `/requester`, `/approver`, `/procurement`, `/finance`, `/admin`. Vào khu vực của vai trò khác sẽ bị chuyển tới trang 403. Đây chỉ là điều hướng; quyền thật vẫn do backend kiểm tra. Các màn hình trong menu hiện là màn hình giữ chỗ, theo danh sách gợi ý ở mục 5 của brief.
