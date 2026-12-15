// Gọi REST API của backend. Lỗi từ API ở dạng application/problem+json
// (xem docs/api-contract.md). Backend hiện trả `title` bằng tiếng Việt, còn giao diện
// dùng tiếng Anh, nên thông báo cho người dùng được chọn theo mã HTTP.

const BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').trim().replace(/\/+$/, '')

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

function apiUrl(path: string): string {
  if (import.meta.env.PROD && !/^https?:\/\/[^/]+/i.test(BASE_URL)) {
    throw new ApiError(0, 'API URL is not configured. Set VITE_API_BASE_URL to the Railway backend URL in Cloudflare Pages and redeploy.')
  }
  return `${BASE_URL}${path}`
}

let authToken: string | null = null
let onUnauthorized: (() => void) | null = null

export function setAuthToken(token: string | null) {
  authToken = token
}

/** Gọi khi API trả 401 cho một request đã gửi kèm token (token hết hạn/không hợp lệ). */
export function setUnauthorizedHandler(handler: (() => void) | null) {
  onUnauthorized = handler
}

export async function apiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  if (init.body !== undefined) headers.set('Content-Type', 'application/json')
  if (authToken) headers.set('Authorization', `Bearer ${authToken}`)

  let response: Response
  try {
    response = await fetch(apiUrl(path), { ...init, headers })
  } catch (err) {
    if (err instanceof ApiError) throw err
    throw new ApiError(0, 'Cannot reach the server. Please check that the backend is running.')
  }

  if (!response.ok) {
    if (response.status === 401 && authToken) onUnauthorized?.()
    throw new ApiError(response.status, statusMessage(response.status))
  }
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

const STATUS_MESSAGES: Record<number, string> = {
  400: 'The submitted data is invalid.',
  401: 'Incorrect username or password, or your session has expired.',
  403: 'You do not have permission to perform this action.',
  404: 'The requested item was not found.',
  409: 'This item has changed or is in a state that does not allow this action.',
}

function statusMessage(status: number): string {
  return STATUS_MESSAGES[status] ?? `Request failed (HTTP ${status}).`
}

/** Gọi API trả văn bản (ví dụ XML xuất báo giá); lỗi xử lý giống apiFetch. */
export async function apiFetchText(path: string, accept: string, signal?: AbortSignal): Promise<string> {
  const headers = new Headers({ Accept: accept })
  if (authToken) headers.set('Authorization', `Bearer ${authToken}`)
  let response: Response
  try {
    response = await fetch(apiUrl(path), { headers, signal })
  } catch (err) {
    if (err instanceof ApiError) throw err
    if (signal?.aborted) throw err
    throw new ApiError(0, 'Cannot reach the server. Please check that the backend is running.')
  }
  if (!response.ok) {
    if (response.status === 401 && authToken) onUnauthorized?.()
    throw new ApiError(response.status, statusMessage(response.status))
  }
  return response.text()
}
