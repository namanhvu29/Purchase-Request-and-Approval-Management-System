import { Lock, LockOpen, Pencil, RefreshCw, Trash2, UserPlus } from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import type { ReactElement } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import {
  createUser,
  deleteUser,
  DISPLAY_NAME_MAX_LENGTH,
  listUsers,
  lockUser,
  unlockUser,
  PASSWORD_MAX_LENGTH,
  PASSWORD_MIN_LENGTH,
  updateUser,
  USERNAME_PATTERN,
  type UserAccount,
} from '../../api/users'
import { useAuth } from '../../auth/AuthContext'
import { isRole, ROLE_AREAS, ROLES } from '../../auth/roles'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { formatDateTime } from '../../utils/format'

const shortDateFormat = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium' })

/** Chỉ ngày (giờ máy người dùng) cho cột Last updated; giờ đầy đủ hiện khi rê chuột. */
function formatShortDate(value: string): string {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? value : shortDateFormat.format(date)
}

function roleLabel(role: string): string {
  return isRole(role) ? ROLE_AREAS[role].label : role
}

const STATUS_FILTERS = [
  { value: '', label: 'All statuses' },
  { value: 'active', label: 'Active' },
  { value: 'locked', label: 'Locked' },
] as const

/**
 * Nút bị khóa không nhận sự kiện chuột nên `title` không hiện; khi bị chặn, bọc nút để rê chuột vào hiện lý do
 * (tooltip CSS `.hint-wrap`) và để trình đọc màn hình đọc được lý do.
 */
function withHint(blocked: string | null, id: string, button: ReactElement): ReactElement {
  if (!blocked) return button
  return (
    <span className="hint-wrap" data-hint={blocked}>
      {button}
      <span id={id} className="visually-hidden">
        {blocked}
      </span>
    </span>
  )
}

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; users: UserAccount[] }

/** Hộp thoại đang mở: tạo mới, hoặc sửa một tài khoản. */
type Editing = { mode: 'create' } | { mode: 'edit'; user: UserAccount }

interface FormValues {
  username: string
  displayName: string
  role: string
  password: string
  confirmPassword: string
}

const EMPTY_FORM: FormValues = { username: '', displayName: '', role: 'Requester', password: '', confirmPassword: '' }

type FormErrors = Partial<Record<keyof FormValues, string>>

function validate(values: FormValues, mode: Editing['mode']): FormErrors {
  const errors: FormErrors = {}
  if (mode === 'create' && !USERNAME_PATTERN.test(values.username.trim().toLowerCase())) {
    errors.username = 'Use 3–100 lowercase letters, numbers, dots, hyphens or underscores.'
  }
  const name = values.displayName.trim()
  if (!name) errors.displayName = 'Enter a display name.'
  else if (name.length > DISPLAY_NAME_MAX_LENGTH) errors.displayName = `Use at most ${DISPLAY_NAME_MAX_LENGTH} characters.`
  // Khi sửa, để trống mật khẩu nghĩa là giữ mật khẩu cũ.
  const needsPassword = mode === 'create' || values.password !== '' || values.confirmPassword !== ''
  if (needsPassword) {
    if (values.password.length < PASSWORD_MIN_LENGTH || values.password.length > PASSWORD_MAX_LENGTH) {
      errors.password = `Use ${PASSWORD_MIN_LENGTH}–${PASSWORD_MAX_LENGTH} characters.`
    } else if (values.confirmPassword !== values.password) {
      errors.confirmPassword = 'The passwords do not match.'
    }
  }
  return errors
}

/**
 * Màn User Accounts của Administrator: danh sách tài khoản, tạo tài khoản, sửa tên hiển thị,
 * đổi vai trò và đặt lại mật khẩu. API chưa có trạng thái khóa nên chưa khóa/mở khóa được.
 */
export function UsersPage() {
  const { user: me, logout } = useAuth()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const search = searchParams.get('q') ?? ''
  const roleFilter = searchParams.get('role') ?? ''
  const statusFilter = searchParams.get('status') ?? ''

  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [reloadKey, setReloadKey] = useState(0)
  const [notice, setNotice] = useState<string | null>(null)

  const [editing, setEditing] = useState<Editing | null>(null)
  const [values, setValues] = useState<FormValues>(EMPTY_FORM)
  const [showErrors, setShowErrors] = useState(false)
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)

  const [deleting, setDeleting] = useState<UserAccount | null>(null)
  const [deleteBusy, setDeleteBusy] = useState(false)
  const [deleteError, setDeleteError] = useState<string | null>(null)

  const [locking, setLocking] = useState<UserAccount | null>(null)
  const [lockBusy, setLockBusy] = useState(false)
  const [lockError, setLockError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    setState((s) => (s.kind === 'ready' ? s : { kind: 'loading' }))
    listUsers(controller.signal)
      .then((users) => setState({ kind: 'ready', users }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setState({ kind: 'error', message: err instanceof ApiError ? err.message : 'Could not load user accounts.' })
      })
    return () => controller.abort()
  }, [reloadKey])

  const users = state.kind === 'ready' ? state.users : []
  // Backend tính "Administrator cuối cùng" trên các Administrator chưa bị khóa.
  const availableAdminCount = users.filter((u) => u.role === 'Administrator' && !u.isLocked).length
  const isLastAvailableAdmin = (u: UserAccount) =>
    u.role === 'Administrator' && !u.isLocked && availableAdminCount <= 1
  const visible = useMemo(() => {
    const q = search.trim().toLowerCase()
    return users.filter(
      (u) =>
        (!roleFilter || u.role === roleFilter) &&
        (!statusFilter || (statusFilter === 'locked') === u.isLocked) &&
        (!q || u.username.includes(q) || u.displayName.toLowerCase().includes(q)),
    )
  }, [users, search, roleFilter, statusFilter])
  const lockedCount = users.filter((u) => u.isLocked).length

  function updateQuery(key: 'q' | 'role' | 'status', value: string) {
    const params = new URLSearchParams(searchParams)
    if (value) params.set(key, value)
    else params.delete(key)
    setSearchParams(params, { replace: true })
  }

  function openCreate() {
    setEditing({ mode: 'create' })
    setValues(EMPTY_FORM)
    setShowErrors(false)
    setSaveError(null)
  }

  function openEdit(user: UserAccount) {
    setEditing({ mode: 'edit', user })
    setValues({ ...EMPTY_FORM, username: user.username, displayName: user.displayName, role: user.role })
    setShowErrors(false)
    setSaveError(null)
  }

  function closeDialog() {
    if (saving) return
    setEditing(null)
  }

  const errors = editing ? validate(values, editing.mode) : {}
  const editingSelf = editing?.mode === 'edit' && editing.user.username === me?.username
  // Backend không cho hạ vai trò của Administrator cuối cùng; chặn trước để báo rõ lý do.
  const demotingLastAdmin =
    editing?.mode === 'edit' &&
    values.role !== 'Administrator' &&
    isLastAvailableAdmin(editing.user)

  async function save() {
    if (!editing) return
    setShowErrors(true)
    if (Object.keys(errors).length > 0 || demotingLastAdmin) return
    setSaving(true)
    setSaveError(null)
    try {
      if (editing.mode === 'create') {
        const created = await createUser({
          username: values.username.trim().toLowerCase(),
          displayName: values.displayName.trim(),
          role: values.role,
          password: values.password,
        })
        setNotice(`Account "${created.username}" created as ${roleLabel(created.role)}.`)
      } else {
        const before = editing.user
        const updated = await updateUser(before.username, {
          displayName: values.displayName.trim(),
          role: values.role,
          password: values.password === '' ? null : values.password,
          version: before.version,
        })
        if (updated.username === me?.username) {
          // Sửa tài khoản của chính mình làm phiên hiện tại hết hiệu lực: đăng nhập lại.
          logout()
          navigate('/login', { replace: true })
          return
        }
        const changes: string[] = []
        if (updated.displayName !== before.displayName) changes.push('display name')
        if (updated.role !== before.role) changes.push(`role (now ${roleLabel(updated.role)})`)
        if (values.password !== '') changes.push('password')
        setNotice(
          changes.length > 0
            ? `Account "${updated.username}" updated: ${changes.join(', ')}. The user needs to sign in again.`
            : `Account "${updated.username}" saved with no changes. The user needs to sign in again.`,
        )
      }
      setEditing(null)
      setReloadKey((k) => k + 1)
    } catch (err) {
      setSaveError(saveErrorMessage(err, editing))
      if (editing.mode === 'edit' && err instanceof ApiError && (err.status === 409 || err.status === 404)) {
        // Tải lại để lần thử sau dùng dữ liệu mới nhất; giữ nguyên nội dung đã nhập.
        const latest = await listUsers().catch(() => null)
        if (latest) {
          setState({ kind: 'ready', users: latest })
          const fresh = latest.find((u) => u.username === editing.user.username)
          if (fresh) setEditing({ mode: 'edit', user: fresh })
        }
      }
    } finally {
      setSaving(false)
    }
  }

  /** Lý do không cho xóa (backend cũng chặn hai trường hợp này); null nghĩa là xóa được. */
  function deleteBlockReason(user: UserAccount): string | null {
    if (user.username === me?.username) return 'You cannot delete the account you are signed in with.'
    if (isLastAvailableAdmin(user)) return 'The last unlocked Administrator account cannot be deleted.'
    return null
  }

  function openDelete(user: UserAccount) {
    setDeleting(user)
    setDeleteError(null)
  }

  async function confirmDelete() {
    if (!deleting || deleteBusy) return
    const target = deleting
    const blocked = deleteBlockReason(target)
    if (blocked) {
      setDeleteError(blocked)
      return
    }
    setDeleteBusy(true)
    setDeleteError(null)
    try {
      await deleteUser(target.username, target.version)
      setState((s) => (s.kind === 'ready' ? { kind: 'ready', users: s.users.filter((u) => u.username !== target.username) } : s))
      setNotice(`Account "${target.username}" deleted. It can no longer sign in.`)
      setDeleting(null)
      setReloadKey((k) => k + 1)
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setNotice(`Account "${target.username}" no longer exists.`)
        setDeleting(null)
        setReloadKey((k) => k + 1)
        return
      }
      if (err instanceof ApiError && err.status === 409) {
        setDeleteError(
          'Not deleted: this account was changed by someone else since the list was loaded, or it is now the last Administrator. The latest data has been loaded; check it before deleting.',
        )
        const latest = await listUsers().catch(() => null)
        if (latest) {
          setState({ kind: 'ready', users: latest })
          const fresh = latest.find((u) => u.username === target.username)
          setDeleting(fresh ?? null)
        }
        return
      }
      setDeleteError(err instanceof ApiError ? err.message : 'Could not delete the account. Please try again.')
    } finally {
      setDeleteBusy(false)
    }
  }

  /** Lý do không cho khóa (backend cũng chặn); mở khóa thì luôn được. */
  function lockBlockReason(user: UserAccount): string | null {
    if (user.isLocked) return null
    if (user.username === me?.username) return 'You cannot lock the account you are signed in with.'
    if (isLastAvailableAdmin(user)) return 'The last unlocked Administrator account cannot be locked.'
    return null
  }

  function openLock(user: UserAccount) {
    setLocking(user)
    setLockError(null)
  }

  async function confirmLock() {
    if (!locking || lockBusy) return
    const target = locking
    const blocked = lockBlockReason(target)
    if (blocked) {
      setLockError(blocked)
      return
    }
    setLockBusy(true)
    setLockError(null)
    try {
      const updated = target.isLocked
        ? await unlockUser(target.username, target.version)
        : await lockUser(target.username, target.version)
      setState((s) =>
        s.kind === 'ready' ? { kind: 'ready', users: s.users.map((u) => (u.username === updated.username ? updated : u)) } : s,
      )
      setNotice(
        updated.isLocked
          ? `Account "${updated.username}" locked. It was signed out and cannot sign in until it is unlocked.`
          : `Account "${updated.username}" unlocked. The user can sign in again with their current password.`,
      )
      setLocking(null)
      setReloadKey((k) => k + 1)
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setNotice(`Account "${target.username}" no longer exists.`)
        setLocking(null)
        setReloadKey((k) => k + 1)
        return
      }
      if (err instanceof ApiError && err.status === 409) {
        const latest = await listUsers().catch(() => null)
        const fresh = latest?.find((u) => u.username === target.username) ?? null
        if (latest) setState({ kind: 'ready', users: latest })
        if (fresh && fresh.isLocked !== target.isLocked) {
          // Người khác đã làm đúng việc này: đóng hộp thoại thay vì đổi nó thành thao tác ngược lại.
          setNotice(`Account "${fresh.username}" was already ${fresh.isLocked ? 'locked' : 'unlocked'} by someone else.`)
          setLocking(null)
          return
        }
        setLockError(
          'Not saved: this account was changed by someone else since the list was loaded, or it is now the last unlocked Administrator. The latest data has been loaded; check it and try again.',
        )
        setLocking(fresh)
        return
      }
      setLockError(err instanceof ApiError ? err.message : 'Could not change the account. Please try again.')
    } finally {
      setLockBusy(false)
    }
  }

  const shownError = (field: keyof FormValues) => (showErrors ? errors[field] : undefined)

  return (
    <section>
      <div className="page-header">
        <div>
          <h2>User Accounts</h2>
          <p className="muted">Create accounts, edit their details, assign roles, and lock or unlock access.</p>
        </div>
        <button type="button" className="icon-text" onClick={openCreate}>
          <UserPlus size={16} aria-hidden="true" />
          New user
        </button>
      </div>

      {notice && (
        <div className="notice success" role="status">
          <span>{notice}</span>
          <button type="button" className="secondary" onClick={() => setNotice(null)}>
            Dismiss
          </button>
        </div>
      )}

      <div className="toolbar">
        <div className="toolbar-filters">
          <label className="inline-field">
            <span>Search</span>
            <input
              type="search"
              value={search}
              placeholder="Username or name"
              onChange={(e) => updateQuery('q', e.target.value)}
            />
          </label>
          <label className="inline-field">
            <span>Role</span>
            <select value={roleFilter} onChange={(e) => updateQuery('role', e.target.value)}>
              <option value="">All roles</option>
              {ROLES.map((role) => (
                <option key={role} value={role}>
                  {roleLabel(role)}
                </option>
              ))}
            </select>
          </label>
          <label className="inline-field">
            <span>Status</span>
            <select value={statusFilter} onChange={(e) => updateQuery('status', e.target.value)}>
              {STATUS_FILTERS.map((f) => (
                <option key={f.value} value={f.value}>
                  {f.label}
                </option>
              ))}
            </select>
          </label>
        </div>
        <button
          type="button"
          className="secondary icon-text"
          onClick={() => setReloadKey((k) => k + 1)}
          disabled={state.kind === 'loading'}
        >
          <RefreshCw size={16} aria-hidden="true" />
          Refresh
        </button>
      </div>

      {state.kind === 'loading' && <p className="muted">Loading user accounts…</p>}

      {state.kind === 'error' && (
        <div className="notice error" role="alert">
          <span>{state.message}</span>
          <button type="button" className="secondary" onClick={() => setReloadKey((k) => k + 1)}>
            Try again
          </button>
        </div>
      )}

      {state.kind === 'ready' && visible.length === 0 && (
        <div className="empty-state">
          <p>{users.length === 0 ? 'There are no user accounts yet.' : 'No accounts match the search and filters.'}</p>
        </div>
      )}

      {state.kind === 'ready' && visible.length > 0 && (
        <>
          <div className="table-wrap">
            <table className="data-table users-table">
              <thead>
                <tr>
                  <th scope="col">Username</th>
                  <th scope="col">Display name</th>
                  <th scope="col">Role</th>
                  <th scope="col">Status</th>
                  <th scope="col">Last updated</th>
                  <th scope="col">
                    <span className="visually-hidden">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {visible.map((u) => (
                  <tr key={u.username}>
                    <td className="mono">
                      {u.username}
                      {u.username === me?.username && <span className="muted you-tag"> (you)</span>}
                    </td>
                    <td>{u.displayName}</td>
                    <td>
                      <span className="status-badge">{roleLabel(u.role)}</span>
                    </td>
                    <td>
                      {u.isLocked ? (
                        <span className="status-badge status-locked">
                          <Lock size={12} aria-hidden="true" /> Locked
                        </span>
                      ) : (
                        <span className="status-badge stage-ready">Active</span>
                      )}
                    </td>
                    <td title={formatDateTime(u.updatedAtUtc)}>{formatShortDate(u.updatedAtUtc)}</td>
                    <td className="row-actions">
                      <div className="row-buttons">
                        <button
                          type="button"
                          className="secondary icon-text"
                          onClick={() => openEdit(u)}
                          aria-label={`Edit ${u.username}`}
                        >
                          <Pencil size={14} aria-hidden="true" />
                          Edit
                        </button>
                        {withHint(
                          lockBlockReason(u),
                          `lock-reason-${u.username}`,
                          <button
                            type="button"
                            className="secondary icon-text"
                            onClick={() => openLock(u)}
                            disabled={lockBlockReason(u) !== null}
                            aria-label={`${u.isLocked ? 'Unlock' : 'Lock'} ${u.username}`}
                            aria-describedby={lockBlockReason(u) ? `lock-reason-${u.username}` : undefined}
                          >
                            {u.isLocked ? <LockOpen size={14} aria-hidden="true" /> : <Lock size={14} aria-hidden="true" />}
                            {u.isLocked ? 'Unlock' : 'Lock'}
                          </button>,
                        )}
                        {withHint(
                          deleteBlockReason(u),
                          `delete-reason-${u.username}`,
                          <button
                            type="button"
                            className="danger-outline icon-text"
                            onClick={() => openDelete(u)}
                            disabled={deleteBlockReason(u) !== null}
                            aria-label={`Delete ${u.username}`}
                            aria-describedby={deleteBlockReason(u) ? `delete-reason-${u.username}` : undefined}
                          >
                            <Trash2 size={14} aria-hidden="true" />
                            Delete
                          </button>,
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <p className="muted small-note">
            Showing {visible.length} of {users.length} accounts{lockedCount > 0 ? `, ${lockedCount} locked` : ''}.
          </p>
        </>
      )}

      <ConfirmDialog
        open={locking !== null}
        title={locking ? `${locking.isLocked ? 'Unlock' : 'Lock'} ${locking.username}?` : 'Lock account?'}
        confirmLabel={
          lockBusy ? 'Saving…' : locking?.isLocked ? 'Unlock account' : 'Lock account'
        }
        danger={locking !== null && !locking.isLocked}
        confirmDisabled={lockBusy}
        onConfirm={confirmLock}
        onCancel={() => {
          if (!lockBusy) setLocking(null)
        }}
      >
        {locking && (
          <>
            {locking.isLocked ? (
              <p>
                <strong>{locking.displayName}</strong> ({roleLabel(locking.role)}) will be able to sign in again with
                their current password.
              </p>
            ) : (
              <>
                <p>
                  <strong>{locking.displayName}</strong> ({roleLabel(locking.role)}) will be signed out right away and
                  will not be able to sign in until the account is unlocked.
                </p>
                <p className="muted">The account and its history are kept. You can unlock it at any time.</p>
              </>
            )}
            {lockError && (
              <div className="notice error" role="alert">
                <span>{lockError}</span>
              </div>
            )}
          </>
        )}
      </ConfirmDialog>

      <ConfirmDialog
        open={deleting !== null}
        title={deleting ? `Delete ${deleting.username}?` : 'Delete account?'}
        confirmLabel={deleteBusy ? 'Deleting…' : 'Delete account'}
        danger
        confirmDisabled={deleteBusy}
        onConfirm={confirmDelete}
        onCancel={() => {
          if (!deleteBusy) setDeleting(null)
        }}
      >
        {deleting && (
          <>
            <p>
              <strong>{deleting.displayName}</strong> ({roleLabel(deleting.role)}) will be removed from the list and
              will no longer be able to sign in.
            </p>
            <p className="muted">
              This cannot be undone from this page, and the username <span className="mono">{deleting.username}</span>{' '}
              cannot be used for a new account. Requests and history already linked to this user are kept.
            </p>
            {deleteError && (
              <div className="notice error" role="alert">
                <span>{deleteError}</span>
              </div>
            )}
          </>
        )}
      </ConfirmDialog>

      <ConfirmDialog
        open={editing !== null}
        title={editing?.mode === 'edit' ? `Edit ${editing.user.username}` : 'New user account'}
        confirmLabel={saving ? 'Saving…' : editing?.mode === 'edit' ? 'Save changes' : 'Create account'}
        confirmDisabled={saving}
        onConfirm={save}
        onCancel={closeDialog}
      >
        <form
          className="user-form"
          noValidate
          onSubmit={(e) => {
            e.preventDefault()
            void save()
          }}
        >
          {editing?.mode === 'create' ? (
            <div className="field">
              <label htmlFor="user-username">
                Username <span className="required">*</span>
              </label>
              <input
                id="user-username"
                autoComplete="off"
                value={values.username}
                onChange={(e) => setValues({ ...values, username: e.target.value.toLowerCase() })}
                aria-invalid={shownError('username') ? true : undefined}
                aria-describedby="user-username-hint"
              />
              <span id="user-username-hint" className={shownError('username') ? 'field-hint text-danger' : 'field-hint muted'}>
                {shownError('username') ??
                  'Used to sign in. Cannot be changed later or reused after the account is deleted.'}
              </span>
            </div>
          ) : (
            <p className="muted">
              Username <strong className="mono">{editing?.mode === 'edit' ? editing.user.username : ''}</strong> cannot
              be changed.
            </p>
          )}

          <div className="field">
            <label htmlFor="user-display-name">
              Display name <span className="required">*</span>
            </label>
            <input
              id="user-display-name"
              autoComplete="off"
              maxLength={DISPLAY_NAME_MAX_LENGTH}
              value={values.displayName}
              onChange={(e) => setValues({ ...values, displayName: e.target.value })}
              aria-invalid={shownError('displayName') ? true : undefined}
            />
            {shownError('displayName') && <span className="field-hint text-danger">{shownError('displayName')}</span>}
          </div>

          <div className="field">
            <label htmlFor="user-role">
              Role <span className="required">*</span>
            </label>
            <select
              id="user-role"
              value={values.role}
              onChange={(e) => setValues({ ...values, role: e.target.value })}
              aria-invalid={showErrors && demotingLastAdmin ? true : undefined}
            >
              {ROLES.map((role) => (
                <option key={role} value={role}>
                  {roleLabel(role)}
                </option>
              ))}
            </select>
            {demotingLastAdmin && (
              <span className="field-hint text-danger">
                This is the only unlocked Administrator account, so its role cannot be changed.
              </span>
            )}
          </div>

          <div className="field">
            <label htmlFor="user-password">
              {editing?.mode === 'edit' ? 'New password' : 'Password'}
              {editing?.mode === 'create' && <span className="required"> *</span>}
            </label>
            <input
              id="user-password"
              type="password"
              autoComplete="new-password"
              maxLength={PASSWORD_MAX_LENGTH}
              value={values.password}
              onChange={(e) => setValues({ ...values, password: e.target.value })}
              aria-invalid={shownError('password') ? true : undefined}
            />
            <span className={shownError('password') ? 'field-hint text-danger' : 'field-hint muted'}>
              {shownError('password') ??
                (editing?.mode === 'edit'
                  ? `Leave blank to keep the current password. ${PASSWORD_MIN_LENGTH}–${PASSWORD_MAX_LENGTH} characters.`
                  : `${PASSWORD_MIN_LENGTH}–${PASSWORD_MAX_LENGTH} characters. Share it with the user in person.`)}
            </span>
          </div>

          {(editing?.mode === 'create' || values.password !== '') && (
            <div className="field">
              <label htmlFor="user-confirm-password">
                Confirm password <span className="required">*</span>
              </label>
              <input
                id="user-confirm-password"
                type="password"
                autoComplete="new-password"
                maxLength={PASSWORD_MAX_LENGTH}
                value={values.confirmPassword}
                onChange={(e) => setValues({ ...values, confirmPassword: e.target.value })}
                aria-invalid={shownError('confirmPassword') ? true : undefined}
              />
              {shownError('confirmPassword') && (
                <span className="field-hint text-danger">{shownError('confirmPassword')}</span>
              )}
            </div>
          )}

          {editing?.mode === 'edit' && (
            <p className="field-hint muted">
              {editingSelf
                ? 'This is your own account: saving signs you out, and you sign in again with the new details.'
                : 'Saving signs this user out of any open session.'}
            </p>
          )}

          {saveError && (
            <div className="notice error" role="alert">
              <span>{saveError}</span>
            </div>
          )}
          {/* Enter trong ô nhập gửi biểu mẫu. */}
          <button type="submit" hidden aria-hidden="true" tabIndex={-1} />
        </form>
      </ConfirmDialog>
    </section>
  )
}

function saveErrorMessage(err: unknown, editing: Editing): string {
  if (!(err instanceof ApiError)) return 'Could not save the account. Please try again.'
  if (editing.mode === 'create') {
    if (err.status === 409) {
      return 'This username is already taken, possibly by a deleted account. Choose another username.'
    }
    if (err.status === 400) return 'The server rejected these details. Check the username, display name and password.'
    return err.message
  }
  if (err.status === 409) {
    return 'Not saved: this account was changed by someone else since you opened it, or it is the last Administrator. The latest data has been loaded; check it and save again.'
  }
  if (err.status === 404) return 'Not saved: this account no longer exists.'
  if (err.status === 400) return 'The server rejected these details. Check the display name and password.'
  return err.message
}
