/**
 * DỮ LIỆU MẪU — backend chưa có API đọc ngân sách còn lại của tháng (chỉ có PUT /api/config/budgets
 * cho Administrator). Số này chỉ để xem giao diện; khi có API thì thay bằng lệnh gọi thật và xóa file này.
 * Việc duyệt vẫn an toàn: backend tự đối chiếu với ngân sách thật khi Finance bấm Approve Quotation.
 */
export const SAMPLE_REMAINING_BUDGET = 5_000_000
