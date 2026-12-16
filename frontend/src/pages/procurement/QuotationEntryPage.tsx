import { ArrowLeft, ArrowRight, Download, ShoppingCart, Trash2, Upload } from 'lucide-react'
import { useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../api/client'
import { hasPurchaseOrder } from '../../api/orders'
import { newOrderPath } from './orders/orderFormat'
import {
  canEditQuotations,
  deleteQuotation,
  exportQuotationXml,
  importQuotationXml,
  MAX_QUOTATIONS,
  MIN_QUOTATIONS,
  quoteProgress,
  type QuotationSummary,
} from '../../api/quotations'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { RequestLoadError } from '../../components/RequestInfo'
import { formatMoney } from '../../utils/format'
import { downloadBlob } from '../../utils/download'
import { QuotationForm } from './QuotationForm'
import { QuoteStatusCallout } from './QuoteStatusCallout'
import { useQuotationData } from './useQuotationData'

const LIST_PATH = '/procurement/quotations'
const MAX_XML_BYTES = 1024 * 1024

/**
 * Enter Quotations: bên trái là đề xuất đã duyệt và các báo giá đã lưu, bên phải là form thêm báo giá,
 * để Procurement Officer vừa nhập giá vừa đối chiếu đề xuất. Mỗi lần lưu là một báo giá của một nhà cung cấp.
 */
export function QuotationEntryPage() {
  const { id = '' } = useParams()
  const [state, reload] = useQuotationData(id, 'entered')
  const [formKey, setFormKey] = useState(0)
  const [notice, setNotice] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<QuotationSummary | null>(null)
  const [deleting, setDeleting] = useState(false)
  const [deleteError, setDeleteError] = useState<string | null>(null)
  const [xmlFile, setXmlFile] = useState<File | null>(null)
  const [importing, setImporting] = useState(false)
  const [importError, setImportError] = useState<string | null>(null)
  const [importDetails, setImportDetails] = useState<string[]>([])
  const [exportingId, setExportingId] = useState<string | null>(null)
  const [exportError, setExportError] = useState<string | null>(null)
  const fileInputRef = useRef<HTMLInputElement>(null)

  const backLink = (
    <Link to={LIST_PATH} className="back-link">
      <ArrowLeft size={16} aria-hidden="true" />
      Back to Approved Requests
    </Link>
  )

  if (state.kind === 'loading') {
    return (
      <section>
        {backLink}
        <p className="muted">Loading request…</p>
      </section>
    )
  }

  if (state.kind === 'error') {
    return (
      <section>
        {backLink}
        <RequestLoadError state={state} onRetry={reload} />
      </section>
    )
  }

  const { request, history, quotations } = state
  const progress = quoteProgress(history)
  const count = quotations.length
  const editable = canEditQuotations(request.status)
  const canAdd = editable && count < MAX_QUOTATIONS
  const comparePath = `${LIST_PATH}/${request.id}/compare`
  // Finance đã duyệt báo giá: chỉ còn xem lại báo giá và tạo/xem đơn hàng.
  const approved = request.status === 'QuoteApproved'
  const ordered = hasPurchaseOrder(request.status)
  const rejected = request.status === 'Rejected'
  const decided = approved || ordered || rejected

  async function handleImport() {
    if (!xmlFile || importing || !canAdd) return
    setImporting(true)
    setImportError(null)
    setImportDetails([])
    setNotice(null)
    try {
      const result = await importQuotationXml(request.id, xmlFile, request.version)
      setXmlFile(null)
      if (fileInputRef.current) fileInputRef.current.value = ''
      setNotice(`Quotation from supplier ${result.supplierCode} imported.`)
      reload()
    } catch (err) {
      setImportError(err instanceof ApiError && err.status === 409
        ? 'The request changed. Review the latest quotations and try again.'
        : err instanceof ApiError ? err.message : 'Could not import the XML file.')
      if (err instanceof ApiError) setImportDetails(err.details)
      if (err instanceof ApiError && err.status === 409) reload()
    } finally {
      setImporting(false)
    }
  }

  async function handleExport(quote: QuotationSummary) {
    if (exportingId) return
    setExportingId(quote.id)
    setExportError(null)
    try {
      const file = await exportQuotationXml(request.id, quote.id)
      downloadBlob(file, `quotation-${quote.id.replaceAll('-', '')}.xml`)
    } catch (err) {
      setExportError(err instanceof ApiError ? err.message : 'Could not download the quotation XML.')
    } finally {
      setExportingId(null)
    }
  }

  async function confirmDelete() {
    if (!toDelete || deleting) return
    const quote = toDelete
    setToDelete(null)
    setDeleting(true)
    setDeleteError(null)
    setNotice(null)
    try {
      await deleteQuotation(request.id, quote.id, request.version)
      setNotice(`Quotation from ${quote.supplierName} deleted.`)
    } catch (err) {
      setDeleteError(
        err instanceof ApiError && err.status === 409
          ? 'The quotation was not deleted because the request has changed. The latest data has been reloaded.'
          : err instanceof ApiError
            ? err.message
            : 'Could not delete the quotation.',
      )
    } finally {
      setDeleting(false)
      reload()
    }
  }

  return (
    <section className="detail-page entry-page">
      {backLink}

      <div className="page-header">
        <h2>Enter Quotations</h2>
      </div>

      {notice && (
        <div className="notice success" role="status">
          {notice}
        </div>
      )}

      {/* Khi đủ báo giá hoặc đề xuất đã qua bước này: cho biết đang chờ ai. */}
      {(count >= MIN_QUOTATIONS || !editable) && (
        <QuoteStatusCallout request={request} progress={progress} quotations={quotations} hideActions={decided} />
      )}

      <div className={decided ? 'entry-layout single' : 'entry-layout'}>
        <div className="entry-side">
          <div className="panel-card">
            <div className="panel-head">
              <h3>Approved Request</h3>
            </div>
            <div className="panel-body">
              <dl className="request-facts">
                <dt>Category</dt>
                <dd>{request.categoryName ?? '—'}</dd>
                <dt>Reason</dt>
                <dd className="reason-text">{request.reason}</dd>
                <dt>Requested by</dt>
                <dd>{request.requesterId}</dd>
              </dl>
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th scope="col">Item</th>
                      <th scope="col" className="num">Approved quantity</th>
                    </tr>
                  </thead>
                  <tbody>
                    {request.lines.map((line) => (
                      <tr key={line.id}>
                        <td>{line.productName}</td>
                        <td className="num">{line.quantity}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>

          <div className="panel-card">
            <div className="panel-head">
              <h3>Saved Quotations</h3>
              <span className="count-pill">{count} saved</span>
            </div>
            <div className="panel-body">
              {deleteError && (
                <div className="notice error" role="alert">
                  {deleteError}
                </div>
              )}
              {exportError && <div className="notice error" role="alert">{exportError}</div>}
              {count > 0 && (
                <ul className="saved-quotes">
                  {quotations.map((q) => (
                    <li key={q.id} className={q.isSelected ? 'selected' : undefined}>
                      <span className="saved-quote-name">
                        {q.supplierName}
                        {q.isSelected && <span className="status-badge stage-ready">Approved</span>}
                      </span>
                      <span className="saved-quote-total">{formatMoney(q.grandTotal)}</span>
                      <button
                        type="button"
                        className="secondary icon-text"
                        aria-label={`Download XML quotation from ${q.supplierName}`}
                        title="Download XML"
                        disabled={exportingId !== null}
                        onClick={() => void handleExport(q)}
                      >
                        <Download size={16} aria-hidden="true" />
                        {exportingId === q.id ? 'Downloading…' : 'XML'}
                      </button>
                      {editable && (
                        <button
                          type="button"
                          className="icon-button danger"
                          aria-label={`Delete quotation from ${q.supplierName}`}
                          title="Delete quotation"
                          disabled={deleting}
                          onClick={() => {
                            setDeleteError(null)
                            setToDelete(q)
                          }}
                        >
                          <Trash2 size={16} aria-hidden="true" />
                        </button>
                      )}
                    </li>
                  ))}
                </ul>
              )}
              {approved ? (
                <Link to={newOrderPath(request.id, 'request')} className="button-link icon-text compare-link">
                  <ShoppingCart size={16} aria-hidden="true" />
                  Create Purchase Order
                </Link>
              ) : ordered ? (
                <Link to={`/procurement/orders/${request.id}`} className="button-link icon-text compare-link">
                  View purchase order
                  <ArrowRight size={16} aria-hidden="true" />
                </Link>
              ) : count < MIN_QUOTATIONS ? (
                <p className="muted">
                  Add {MIN_QUOTATIONS}–{MAX_QUOTATIONS} quotations to compare suppliers.
                </p>
              ) : (
                <Link to={comparePath} className="button-link icon-text compare-link">
                  Compare quotations
                  <ArrowRight size={16} aria-hidden="true" />
                </Link>
              )}
            </div>
          </div>
        </div>

        {!decided && (
        <div className="entry-main">
          {canAdd ? (
            <>
              <div className="panel-card xml-import-panel">
                <div className="panel-head"><h3>Import quotation XML</h3></div>
                <div className="panel-body">
                  <p className="muted">Upload an XML quotation for this request (maximum 1 MB).</p>
                  <div className="xml-import-controls">
                    <label htmlFor="quotation-xml-file">XML file</label>
                    <input
                      ref={fileInputRef}
                      id="quotation-xml-file"
                      type="file"
                      accept=".xml,application/xml,text/xml"
                      disabled={importing}
                      onChange={(event) => {
                        const file = event.target.files?.[0] ?? null
                        setXmlFile(file && file.size > 0 && file.size <= MAX_XML_BYTES && file.name.toLowerCase().endsWith('.xml') ? file : null)
                        setImportDetails([])
                        setImportError(file && (!file.name.toLowerCase().endsWith('.xml') || file.size === 0 || file.size > MAX_XML_BYTES)
                          ? 'Choose a nonempty .xml file no larger than 1 MB.' : null)
                      }}
                    />
                    <button type="button" className="icon-text" disabled={!xmlFile || importing} onClick={() => void handleImport()}>
                      <Upload size={16} aria-hidden="true" />
                      {importing ? 'Importing…' : 'Import XML'}
                    </button>
                  </div>
                  {importError && (
                    <div className="notice error xml-import-error" role="alert">
                      <div>
                        <p>{importError}</p>
                        {importDetails.length > 0 && <ul>{importDetails.map((detail, index) => <li key={index}>{detail}</li>)}</ul>}
                      </div>
                    </div>
                  )}
                </div>
              </div>
              <QuotationForm
                key={`${request.version}-${formKey}`}
                request={request}
                quotedSupplierIds={quotations.map((q) => q.supplierId)}
                onCancel={() => setFormKey((k) => k + 1)}
                onConflict={reload}
                onSaved={() => {
                  setNotice(
                    count + 1 >= MIN_QUOTATIONS
                      ? 'Quotation saved. You can now compare the quotations.'
                      : 'Quotation saved. Add one more to compare.',
                  )
                  reload()
                }}
              />
            </>
          ) : (
            <div className="panel-card">
              <div className="panel-head">
                <h3>Add Supplier Quotation</h3>
              </div>
              <div className="panel-body">
                <p className="muted">
                  {editable
                    ? `This request already has the maximum of ${MAX_QUOTATIONS} quotations. Delete one to add another supplier.`
                    : 'Quotations can no longer be added to this request.'}
                </p>
                {count >= MIN_QUOTATIONS && (
                  <Link to={comparePath} className="button-link icon-text compare-link">
                    Compare quotations
                    <ArrowRight size={16} aria-hidden="true" />
                  </Link>
                )}
              </div>
            </div>
          )}
        </div>
        )}
      </div>

      <ConfirmDialog
        open={toDelete !== null}
        title="Delete this quotation?"
        confirmLabel="Delete quotation"
        danger
        onConfirm={() => void confirmDelete()}
        onCancel={() => setToDelete(null)}
      >
        {toDelete && (
          <>
            <p>
              Delete the quotation from <strong>{toDelete.supplierName}</strong> ({formatMoney(toDelete.grandTotal)})?
            </p>
            {progress.confirmedQuoteId && (
              <p className="muted">Finance has already confirmed the budget. Deleting a quotation removes that confirmation.</p>
            )}
          </>
        )}
      </ConfirmDialog>
    </section>
  )
}
