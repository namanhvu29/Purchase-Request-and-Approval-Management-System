import {
  Building2,
  ClipboardCheck,
  FilePlus,
  Files,
  LayoutDashboard,
  PackageCheck,
  ReceiptText,
  Settings,
  ShoppingCart,
  Users,
  Wallet,
} from 'lucide-react'
import type { LucideIcon } from 'lucide-react'

// Tên vai trò khớp với claim `role` mà backend trả về (backend/PurchaseRequests.Api/Auth.cs).

export const ROLES = [
  'Requester',
  'Approver',
  'ProcurementOfficer',
  'FinanceOfficer',
  'Administrator',
] as const

export type Role = (typeof ROLES)[number]

export function isRole(value: string): value is Role {
  return (ROLES as readonly string[]).includes(value)
}

export interface NavItem {
  path: string
  label: string
  icon: LucideIcon
}

export interface RoleArea {
  label: string
  /** Đường dẫn gốc của khu vực; người dùng được chuyển tới đây sau khi đăng nhập. */
  basePath: string
  /** Màn hình theo gợi ý mục 5 của brief; chưa phải thiết kế cuối cùng. */
  nav: NavItem[]
}

export const ROLE_AREAS: Record<Role, RoleArea> = {
  Requester: {
    label: 'Requester',
    basePath: '/requester',
    nav: [
      { path: 'requests', label: 'My Requests', icon: Files },
      { path: 'requests/new', label: 'New Request', icon: FilePlus },
    ],
  },
  Approver: {
    label: 'Approver',
    basePath: '/approver',
    nav: [
      { path: 'need-queue', label: 'Need Approval Queue', icon: ClipboardCheck },
      { path: 'quote-queue', label: 'Quotation Approval Queue', icon: ReceiptText },
      { path: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
    ],
  },
  ProcurementOfficer: {
    label: 'Procurement Officer',
    basePath: '/procurement',
    nav: [
      { path: 'quotations', label: 'Quotations', icon: ReceiptText },
      { path: 'suppliers', label: 'Suppliers', icon: Building2 },
      { path: 'orders', label: 'Purchase Orders', icon: ShoppingCart },
    ],
  },
  FinanceOfficer: {
    label: 'Finance Officer',
    basePath: '/finance',
    nav: [
      { path: 'budget', label: 'Budget Confirmation', icon: Wallet },
      { path: 'receipts', label: 'Receiving & Reconciliation', icon: PackageCheck },
      { path: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
    ],
  },
  Administrator: {
    label: 'Administrator',
    basePath: '/admin',
    nav: [
      { path: 'users', label: 'User Accounts', icon: Users },
      { path: 'settings', label: 'Settings', icon: Settings },
    ],
  },
}
