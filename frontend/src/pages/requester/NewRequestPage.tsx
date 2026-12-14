import { RequestForm } from './RequestForm'

/** Tạo đề xuất mới: lưu nháp hoặc gửi duyệt luôn. */
export function NewRequestPage() {
  return (
    <section className="form-page">
      <div className="page-header">
        <div>
          <h2>New Request</h2>
          <p className="muted">
            Describe what you need and why. Save it as a draft, or submit it for approval now.
          </p>
        </div>
      </div>
      <RequestForm />
    </section>
  )
}
