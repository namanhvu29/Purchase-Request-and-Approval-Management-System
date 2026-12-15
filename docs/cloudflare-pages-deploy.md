# Checklist triển khai Frontend lên Cloudflare Pages

Frontend là trang tĩnh (React + Vite) build ra thư mục `frontend/dist`, gọi API backend trên Railway. Làm phần Railway trước (xem `docs/railway-deploy-checklist.md`) để có URL API.

## 1. Tạo project

Cloudflare Dashboard → **Workers & Pages** → **Create** → **Pages** → **Connect to Git** → chọn repo `Purchase-Request-and-Approval-Management-System`.

## 2. Build settings

| Mục | Giá trị |
| --- | --- |
| Production branch | `main` |
| Framework preset | `None` (hoặc `React (Vite)`, miễn lệnh và thư mục đúng như dưới) |
| Root directory (advanced) | `frontend` |
| Build command | `npm run build` |
| Build output directory | `dist` (tính từ Root directory, tức `frontend/dist`) |

Phiên bản Node lấy từ `frontend/.node-version` (Node 22; Vite 8 cần Node 20.19+ hoặc 22.12+). Nếu build báo lỗi phiên bản Node, thêm biến `NODE_VERSION` = `22`.

## 3. Biến môi trường (Settings → Variables and Secrets)

| Biến | Giá trị | Ghi chú |
| --- | --- | --- |
| `VITE_API_BASE_URL` | `https://<railway-domain>.up.railway.app` | URL gốc của API, không có `/api`, không có `/` ở cuối. Khai báo cho cả **Production** và **Preview** |

Biến này được ghép vào file JavaScript **lúc build**, không đọc lúc chạy. Đổi giá trị thì phải build lại: **Deployments** → bản mới nhất → **Retry deployment**. Không khai báo biến này thì frontend gọi `/api` trên chính domain Pages và mọi lệnh gọi API đều lỗi.

## 4. CORS ở backend (Railway)

Trong biến của service backend trên Railway:

| Biến | Giá trị |
| --- | --- |
| `Cors__AllowedOrigins__0` | `https://<project>.pages.dev` (origin chính xác: có `https://`, không có `/` ở cuối) |

Backend chỉ cho phép đúng các origin đã khai báo. Bản preview của Pages có domain khác (`https://<mã>.<project>.pages.dev`), nên sẽ bị chặn trừ khi thêm `Cors__AllowedOrigins__1`. Đổi biến xong Railway tự khởi động lại backend.

## 5. Mở trực tiếp đường dẫn (deep link)

Không cần cấu hình thêm. Khi thư mục build không có `404.html`, Cloudflare Pages coi đây là ứng dụng một trang và trả `index.html` cho mọi đường dẫn, ví dụ `/finance/receipts` hay `/procurement/quotations/<id>`; React Router hiển thị đúng màn hình. Đừng thêm file `404.html` vào `frontend/public`, vì như vậy Pages sẽ trả trang 404 thay cho app.

Đường dẫn không tồn tại hiện trang "404 — Page not found" của app. Mở link sâu khi chưa đăng nhập thì app chuyển sang Sign in, đăng nhập đúng vai trò xong quay lại trang đó.

## 6. Kiểm tra sau khi deploy

1. Mở `https://<railway-domain>.up.railway.app/health` → `{"status":"ok"}`.
2. Mở `https://<project>.pages.dev/finance/receipts` trực tiếp → trang Sign in (không phải lỗi 404 của Cloudflare).
3. Đăng nhập `financeofficer` → quay lại Receiving & Reconciliation và tải được danh sách đơn.
4. Mở DevTools → **Console**/**Network**: không có lỗi CORS; các request tới `.../api/...` trên domain Railway.
5. Tải lại trang (F5) ở một màn hình sâu, ví dụ trang nhận hàng của một đơn → vẫn mở được (phải đăng nhập lại vì phiên lưu theo tab).

## Lỗi thường gặp

| Hiện tượng | Nguyên nhân thường gặp |
| --- | --- |
| "Cannot reach the server" khi đăng nhập | Thiếu hoặc sai `VITE_API_BASE_URL`, hoặc đổi biến mà chưa build lại; backend Railway đang dừng |
| Console báo `blocked by CORS policy` | `Cors__AllowedOrigins__0` không khớp chính xác domain Pages (thiếu `https://`, thừa `/`, hoặc đang mở bản preview) |
| Build lỗi ở bước `tsc -b` hoặc báo phiên bản Node | Root directory chưa đặt `frontend`, hoặc Node quá cũ (xem mục 2) |
