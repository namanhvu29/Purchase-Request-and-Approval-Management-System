import type { ReactElement } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { HomeRedirect, RequireRole } from './auth/RequireRole'
import { ROLE_AREAS, ROLES } from './auth/roles'
import { AppLayout } from './layout/AppLayout'
import { LoginPage } from './pages/LoginPage'
import { MyRequestsPage } from './pages/requester/MyRequestsPage'
import { NewRequestPage } from './pages/requester/NewRequestPage'
import { RequestDetailPage } from './pages/requester/RequestDetailPage'
import { EditRequestPage } from './pages/requester/EditRequestPage'
import { NeedQueuePage } from './pages/approver/NeedQueuePage'
import { NeedReviewPage } from './pages/approver/NeedReviewPage'
import { QuoteQueuePage } from './pages/finance/QuoteQueuePage'
import { QuoteReviewPage } from './pages/finance/QuoteReviewPage'
import { ReceivingQueuePage } from './pages/finance/ReceivingQueuePage'
import { ReceivingPage } from './pages/finance/ReceivingPage'
import { DashboardPage } from './pages/finance/DashboardPage'
import { QuotationRequestsPage } from './pages/procurement/QuotationRequestsPage'
import { QuotationEntryPage } from './pages/procurement/QuotationEntryPage'
import { NewOrderPage } from './pages/procurement/orders/NewOrderPage'
import { OrderDetailPage } from './pages/procurement/orders/OrderDetailPage'
import { PurchaseOrdersPage } from './pages/procurement/orders/PurchaseOrdersPage'
import { UsersPage } from './pages/admin/UsersPage'
import { MonthlyBudgetPage } from './pages/admin/MonthlyBudgetPage'
import { CompareQuotationsPage } from './pages/procurement/CompareQuotationsPage'
import { SuppliersPage } from './pages/procurement/SuppliersPage'
import { ForbiddenPage, NotFoundPage, PlaceholderPage } from './pages/StatusPages'

/** Màn hình đã làm, theo đường dẫn đầy đủ; mục menu chưa có ở đây hiển thị PlaceholderPage. */
const PAGES: Record<string, ReactElement> = {
  '/requester/requests': <MyRequestsPage />,
  '/requester/requests/new': <NewRequestPage />,
  '/approver/need-queue': <NeedQueuePage />,
  '/procurement/quotations': <QuotationRequestsPage />,
  '/procurement/suppliers': <SuppliersPage />,
  '/procurement/orders': <PurchaseOrdersPage />,
  '/finance/quote-queue': <QuoteQueuePage />,
  '/finance/receipts': <ReceivingQueuePage />,
  '/finance/dashboard': <DashboardPage />,
  '/admin/users': <UsersPage />,
  '/admin/budget': <MonthlyBudgetPage />,
}

/** Màn hình không có trên menu (ví dụ trang chi tiết), theo đường dẫn gốc của vai trò. */
const EXTRA_ROUTES: Record<string, { path: string; element: ReactElement }[]> = {
  '/requester': [
    { path: 'requests/:id', element: <RequestDetailPage /> },
    { path: 'requests/:id/edit', element: <EditRequestPage /> },
  ],
  '/approver': [{ path: 'need-queue/:id', element: <NeedReviewPage /> }],
  '/finance': [
    { path: 'quote-queue/:id', element: <QuoteReviewPage /> },
    { path: 'receipts/:id', element: <ReceivingPage /> },
  ],
  '/procurement': [
    { path: 'quotations/:id', element: <QuotationEntryPage /> },
    { path: 'quotations/:id/compare', element: <CompareQuotationsPage /> },
    { path: 'orders/new', element: <NewOrderPage /> },
    { path: 'orders/:id', element: <OrderDetailPage /> },
  ],
}

/**
 * Đường dẫn của các màn trống đã bỏ khỏi menu, chuyển về màn thay thế để link cũ (bookmark, link đã gửi) vẫn dùng được.
 * Nằm trong khu vực của vai trò nên vẫn kiểm tra quyền như các màn khác.
 */
const LEGACY_REDIRECTS: Record<string, { path: string; to: string }[]> = {
  '/approver': [{ path: 'dashboard', to: 'need-queue' }],
  '/finance': [{ path: 'budget', to: 'quote-queue' }],
}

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
                <Route key={item.path} path={item.path} element={
                    PAGES[`${area.basePath}/${item.path}`] ?? <PlaceholderPage title={item.label} />
                  } />
              ))}
              {(EXTRA_ROUTES[area.basePath] ?? []).map((route) => (
                <Route key={route.path} path={route.path} element={route.element} />
              ))}
              {(LEGACY_REDIRECTS[area.basePath] ?? []).map((route) => (
                <Route key={route.path} path={route.path} element={<Navigate to={`${area.basePath}/${route.to}`} replace />} />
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
