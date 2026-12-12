import { Navigate, Route, Routes } from 'react-router-dom'
import { HomeRedirect, RequireRole } from './auth/RequireRole'
import { ROLE_AREAS, ROLES } from './auth/roles'
import { AppLayout } from './layout/AppLayout'
import { LoginPage } from './pages/LoginPage'
import { ForbiddenPage, NotFoundPage, PlaceholderPage } from './pages/StatusPages'

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/" element={<HomeRedirect />} />

      {/* Mỗi vai trò có một khu vực riêng; vào khu vực của vai trò khác sẽ bị chuyển tới /forbidden. */}
      {ROLES.map((role) => {
        const area = ROLE_AREAS[role]
        return (
          <Route key={role} path={area.basePath} element={<RequireRole role={role} />}>
            <Route element={<AppLayout />}>
              <Route index element={<Navigate to={area.nav[0].path} replace />} />
              {area.nav.map((item) => (
                <Route key={item.path} path={item.path} element={<PlaceholderPage title={item.label} />} />
              ))}
            </Route>
          </Route>
        )
      })}

      <Route path="/forbidden" element={<ForbiddenPage />} />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}
