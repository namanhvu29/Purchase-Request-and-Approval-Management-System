const dateTimeFormat = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' })

/** Hiển thị thời gian UTC từ API theo giờ máy người dùng; chuỗi lạ thì giữ nguyên. */
export function formatDateTime(value: string): string {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? value : dateTimeFormat.format(date)
}

const moneyFormat = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'VND' })
const dateFormat = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium' })

/** Số tiền VND, ví dụ "₫1,250,000". */
export function formatMoney(value: number): string {
  return moneyFormat.format(value)
}

/** Ngày không có giờ (yyyy-MM-dd từ API); chuỗi lạ thì giữ nguyên. */
export function formatDate(value: string): string {
  const [y, m, d] = value.split('-').map(Number)
  if (!y || !m || !d) return value
  return dateFormat.format(new Date(y, m - 1, d))
}

/** Ngày yyyy-MM-dd đã qua so với hôm nay (theo giờ máy). */
export function isPastDate(value: string): boolean {
  const [y, m, d] = value.split('-').map(Number)
  if (!y || !m || !d) return false
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  return new Date(y, m - 1, d) < today
}
