import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './AuthContext'
import { ROLE_AREAS } from './roles'
import type { Role } from './roles'

/**
 * Chặn route theo vai trò ở phía giao diện. Đây chỉ là điều hướng cho người dùng;
 * quyền thật vẫn do backend kiểm tra (401/403).
 */
export function RequireRole({ role }: { role?: Role }) {
  const { user, restoring } = useAuth()
  const location = useLocation()

  if (restoring) return <p className="centered muted">Loading session…</p>
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (role && user.role !== role) return <Navigate to="/forbidden" replace />
  return <Outlet />
}

export function HomeRedirect() {
  const { user, restoring } = useAuth()
  if (restoring) return <p className="centered muted">Loading session…</p>
  if (!user) return <Navigate to="/login" replace />
  return <Navigate to={ROLE_AREAS[user.role].basePath} replace />
}
