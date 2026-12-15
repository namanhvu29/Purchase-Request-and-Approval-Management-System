import { apiFetch } from './client'

// Ngân sách tháng (docs/api-contract.md, mục /api/config/budgets).
// Backend chỉ lưu một con số cho mỗi tháng: ngân sách còn lại (availableAmount). Finance duyệt báo giá
// thì số này bị trừ đi; Admin lưu thì số mới thay hẳn số còn lại cũ.

export interface MonthlyBudget {
  /** Tháng dạng yyyyMM, ví dụ 202612. */
  monthKey: number
  availableAmount: number
}

export const MIN_BUDGET_YEAR = 2000
export const MAX_BUDGET_YEAR = 2100

export function toMonthKey(year: number, month: number): number {
  return year * 100 + month
}

/** Tháng hiện tại theo UTC, giống cách backend tính. */
export function currentUtcMonth(now = new Date()): { year: number; month: number } {
  return { year: now.getUTCFullYear(), month: now.getUTCMonth() + 1 }
}

/** GET /api/config/budgets/current — ngân sách còn lại của tháng UTC hiện tại; 404 nếu chưa đặt. */
export function getCurrentBudget(signal?: AbortSignal): Promise<MonthlyBudget> {
  return apiFetch('/api/config/budgets/current', { signal })
}

/** PUT /api/config/budgets/{yyyyMM} — Administrator đặt ngân sách còn lại của một tháng (số ≥ 0). */
export function setMonthlyBudget(monthKey: number, amount: number): Promise<MonthlyBudget> {
  return apiFetch(`/api/config/budgets/${monthKey}`, { method: 'PUT', body: JSON.stringify({ amount }) })
}
