import { CircleUser, LogOut, ShoppingBag } from 'lucide-react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { ROLE_AREAS } from '../auth/roles'

export function AppLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  if (!user) return null

  const area = ROLE_AREAS[user.role]
  // Tài khoản demo của backend có tên dạng "Demo Approver"; với các tài khoản này chỉ hiện
  // tên vai trò (không có chữ "Demo"). Tài khoản thật hiện họ tên, bên dưới là tên vai trò.
  const isDemoAccount = /^Demo\s/i.test(user.displayName)

  // Mục menu đang chọn: mục có đường dẫn dài nhất khớp với URL, để trang con không có trên menu
  // (ví dụ /requester/requests/<id>) vẫn tô "My Requests", còn /requester/requests/new chỉ tô "New Request".
  const activePath = area.nav
    .map((item) => `${area.basePath}/${item.path}`)
    .filter((full) => pathname === full || pathname.startsWith(`${full}/`))
    .sort((a, b) => b.length - a.length)[0]

  function handleLogout() {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className="shell">
      <header className="topbar">
        <div className="brand">
          <span className="brand-logo" aria-hidden="true">
            <ShoppingBag size={20} />
          </span>
          <span>Purchase Request and Approval Management System</span>
        </div>
        <div className="user">
          <CircleUser className="user-avatar" size={32} strokeWidth={1.5} aria-hidden="true" />
          <div className="user-text">
            {!isDemoAccount && <span className="user-name">{user.displayName}</span>}
            <span className="user-role">{area.label}</span>
          </div>
          <button type="button" className="secondary icon-button" onClick={handleLogout}>
            <LogOut size={16} aria-hidden="true" />
            Sign out
          </button>
        </div>
      </header>
      <nav className="sidebar" aria-label="Main navigation">
        <span className="sidebar-caption">Menu</span>
        {area.nav.map((item) => (
          <NavLink
            key={item.path}
            to={`${area.basePath}/${item.path}`}
            className={() => (`${area.basePath}/${item.path}` === activePath ? 'active' : undefined)}
            aria-current={`${area.basePath}/${item.path}` === activePath ? 'page' : undefined}
            end
          >
            <item.icon size={18} aria-hidden="true" />
            <span>{item.label}</span>
          </NavLink>
        ))}
      </nav>
      <main className="content">
        <Outlet />
      </main>
    </div>
  )
}
