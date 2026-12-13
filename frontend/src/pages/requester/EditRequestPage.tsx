import { ArrowLeft } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { getRequest, type RequestDetail } from '../../api/requests'
import { StatusBadge } from '../../components/StatusBadge'
import { RequestForm } from './RequestForm'
import { REQUESTER_LABELS } from './requesterStatus'

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; status: number; message: string }
  | { kind: 'ready'; request: RequestDetail }

/** Sửa đề xuất: bản nháp (sửa tiếp/gửi/xóa) hoặc đề xuất bị trả lại (sửa rồi gửi lại). */
export function EditRequestPage() {
  const { id = '' } = useParams()
  const [state, setState] = useState<LoadState>({ kind: 'loading' })

  useEffect(() => {
    const controller = new AbortController()
    setState({ kind: 'loading' })
    getRequest(id, controller.signal)
      .then((request) => setState({ kind: 'ready', request }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        if (err instanceof ApiError) setState({ kind: 'error', status: err.status, message: err.message })
        else setState({ kind: 'error', status: 0, message: 'Could not load this request.' })
      })
    return () => controller.abort()
  }, [id])

  const backLink = (
    <Link to={`/requester/requests/${id}`} className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Request details
    </Link>
  )

  if (state.kind === 'loading') {
    return (
      <section className="form-page">
        {backLink}
        <p className="muted">Loading request…</p>
      </section>
    )
  }

  if (state.kind === 'error') {
    return (
      <section className="form-page">
        <Link to="/requester/requests" className="back-link">
          <ArrowLeft size={16} aria-hidden="true" />
          My Requests
        </Link>
        <h2>{state.status === 404 ? 'Request not found' : 'Could not load this request'}</h2>
        <p className="muted">
          {state.status === 404
            ? 'This request does not exist, was deleted, or you do not have access to it.'
            : state.message}
        </p>
      </section>
    )
  }

  const { request } = state
  const editable = request.status === 'Draft' || request.status === 'Returned'

  if (!editable) {
    return (
      <section className="form-page">
        {backLink}
        <h2>This request can no longer be edited</h2>
        <p className="muted">Only drafts and requests returned by the approver can be edited.</p>
      </section>
    )
  }

  const isReturned = request.status === 'Returned'

  return (
    <section className="form-page">
      {backLink}
      <div className="page-header">
        <div>
          <h2>{isReturned ? 'Edit and resubmit' : 'Edit draft'}</h2>
          <p className="muted">
            {isReturned
              ? 'Update the request based on the approver’s note, then resubmit it for approval.'
              : 'Continue editing, save, submit for approval, or delete this draft.'}
          </p>
        </div>
        <StatusBadge status={request.status} labels={REQUESTER_LABELS} />
      </div>
      <RequestForm key={request.id} initial={request} />
    </section>
  )
}
