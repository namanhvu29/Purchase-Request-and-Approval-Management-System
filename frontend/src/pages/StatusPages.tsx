import { Link } from 'react-router-dom'

/** Màn hình giữ chỗ cho các chức năng chưa làm; sẽ thay bằng màn hình thật theo từng issue. */
export function PlaceholderPage({ title }: { title: string }) {
  return (
    <section>
      <h2>{title}</h2>
      <p className="muted">This screen has not been built yet.</p>
    </section>
  )
}

export function ForbiddenPage() {
  return (
    <main className="centered">
      <h1>403 — Access denied</h1>
      <p className="muted">Your account is not allowed to access this area.</p>
      <Link to="/">Go to my home page</Link>
    </main>
  )
}

export function NotFoundPage() {
  return (
    <main className="centered">
      <h1>404 — Page not found</h1>
      <Link to="/">Go to my home page</Link>
    </main>
  )
}
