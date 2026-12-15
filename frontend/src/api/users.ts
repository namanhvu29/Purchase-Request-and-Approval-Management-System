import { apiFetch } from './client'

// Quản lý tài khoản của Administrator (docs/api-contract.md, mục /api/admin/users).

export interface UserAccount {
  username: string
  displayName: string
  role: string
  /** Tài khoản bị khóa vẫn hiện trong danh sách nhưng không đăng nhập được. */
  isLocked: boolean
  /** Tăng sau mỗi lần sửa; gửi lại khi sửa để phát hiện người khác đã sửa trước (409). */
  version: number
  createdAtUtc: string
  updatedAtUtc: string
}

/** Tên đăng nhập: 3–100 ký tự chữ thường, số, dấu chấm, gạch dưới, gạch ngang (backend tự chuyển chữ thường). */
export const USERNAME_PATTERN = /^[a-z0-9._-]{3,100}$/
export const DISPLAY_NAME_MAX_LENGTH = 200
export const PASSWORD_MIN_LENGTH = 8
export const PASSWORD_MAX_LENGTH = 128

/** GET /api/admin/users — tài khoản chưa xóa (kể cả bị khóa), xếp theo tên đăng nhập. */
export function listUsers(signal?: AbortSignal): Promise<UserAccount[]> {
  return apiFetch('/api/admin/users', { signal })
}

/** POST /api/admin/users — 409 nếu tên đăng nhập đã dùng, kể cả của tài khoản đã xóa. */
export function createUser(input: {
  username: string
  displayName: string
  role: string
  password: string
}): Promise<UserAccount> {
  return apiFetch('/api/admin/users', { method: 'POST', body: JSON.stringify(input) })
}

/**
 * PUT /api/admin/users/{username} — sửa tên hiển thị, vai trò, và mật khẩu nếu có (null giữ nguyên).
 * Mọi lần sửa làm phiên đăng nhập hiện có của tài khoản đó hết hiệu lực.
 * 409 khi version cũ hoặc khi hạ vai trò của Administrator cuối cùng.
 */
export function updateUser(
  username: string,
  input: { displayName: string; role: string; password: string | null; version: number },
): Promise<UserAccount> {
  return apiFetch(`/api/admin/users/${encodeURIComponent(username)}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  })
}

/**
 * DELETE /api/admin/users/{username}?version= — xóa mềm: tài khoản biến mất khỏi danh sách, không đăng nhập được,
 * không khôi phục được và tên đăng nhập không dùng lại được. 409 khi version cũ, xóa chính mình
 * hoặc xóa Administrator cuối cùng.
 */
export function deleteUser(username: string, version: number): Promise<void> {
  return apiFetch(`/api/admin/users/${encodeURIComponent(username)}?version=${version}`, { method: 'DELETE' })
}

/**
 * PUT /api/admin/users/{username}/lock — khóa: tài khoản không đăng nhập được, phiên đang mở hết hiệu lực ngay.
 * 409 khi version cũ, đã khóa sẵn, khóa chính mình hoặc khóa Administrator cuối cùng còn mở.
 */
export function lockUser(username: string, version: number): Promise<UserAccount> {
  return apiFetch(`/api/admin/users/${encodeURIComponent(username)}/lock`, {
    method: 'PUT',
    body: JSON.stringify({ version }),
  })
}

/** PUT /api/admin/users/{username}/unlock — mở khóa; người dùng đăng nhập lại bằng mật khẩu hiện tại. 409 khi version cũ hoặc chưa bị khóa. */
export function unlockUser(username: string, version: number): Promise<UserAccount> {
  return apiFetch(`/api/admin/users/${encodeURIComponent(username)}/unlock`, {
    method: 'PUT',
    body: JSON.stringify({ version }),
  })
}
