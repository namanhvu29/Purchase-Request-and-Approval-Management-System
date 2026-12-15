import { Plus, Save, Send, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import type { FocusEvent, FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useCategories, type ProductCategory } from '../../api/catalog'
import { ApiError } from '../../api/client'
import {
  addRequestLine,
  changeCategory,
  createRequest,
  deleteDraft,
  deleteRequestLine,
  editRequest,
  editRequestLine,
  PRODUCT_NAME_MAX_LENGTH,
  QUANTITY_MAX,
  REASON_MAX_LENGTH,
  submitRequest,
  type LineInputPayload,
  type RequestDetail,
} from '../../api/requests'
import { ConfirmDialog } from '../../components/ConfirmDialog'

/** Giá trị ô Item: chưa chọn, hàng Other (tự nhập tên) hoặc id mặt hàng có sẵn. */
type ItemChoice = '' | typeof OTHER_ITEM | `${number}`
const OTHER_ITEM = 'other'

interface LineInput {
  key: number
  /** Id dòng hàng trên server; chưa có nghĩa là dòng mới chưa lưu. */
  id?: string
  item: ItemChoice
  /** Tên tự nhập, chỉ dùng khi là hàng Other. */
  productName: string
  quantity: string
}

interface FieldErrors {
  category?: string
  reason?: string
  lines: Record<number, { item?: string; productName?: string; quantity?: string }>
}

/** Trạng thái đã lưu trên server, dùng để so sánh và chỉ gửi phần thay đổi. */
interface Baseline {
  id: string
  version: number
  reason: string
  categoryCode: string | null
  lines: Map<string, LineInputPayload>
}

type SaveMode = 'draft' | 'submit'
type Confirm = 'submit' | 'delete' | { kind: 'category'; code: string } | null

let nextKey = 1
const emptyLine = (): LineInput => ({ key: nextKey++, item: '', productName: '', quantity: '' })

function toBaseline(request: RequestDetail): Baseline {
  return {
    id: request.id,
    version: request.version,
    reason: request.reason,
    categoryCode: request.categoryCode,
    lines: new Map(
      request.lines.map((l) => [
        l.id,
        { productName: l.productName, catalogItemId: l.catalogItemId, quantity: l.quantity },
      ]),
    ),
  }
}

/** Dòng hàng trên form từ dữ liệu đã lưu. */
function toLineInputs(request: RequestDetail): LineInput[] {
  return request.lines.map((l) => ({
    key: nextKey++,
    id: l.id,
    item: l.catalogItemId !== null ? (String(l.catalogItemId) as ItemChoice) : OTHER_ITEM,
    productName: l.catalogItemId !== null ? '' : l.productName,
    quantity: String(l.quantity),
  }))
}

/** Dòng đang chọn mặt hàng có sẵn (không phải Other hay chưa chọn). */
const isCatalogChoice = (item: ItemChoice): item is `${number}` => item !== '' && item !== OTHER_ITEM

/** Dòng nhập tên tự do: chọn Other ở ô Item, hoặc cả đề xuất thuộc danh mục Other. */
const isFreeText = (line: LineInput, category: ProductCategory | undefined) =>
  category?.isOther === true || line.item === OTHER_ITEM

/** Bỏ khoảng trắng đầu/cuối và gộp nhiều khoảng trắng liền nhau, giống backend. */
const collapseSpaces = (value: string) => value.trim().replace(/\s+/g, ' ')

function toPayload(line: LineInput, category: ProductCategory | undefined): LineInputPayload {
  const quantity = Number(line.quantity)
  if (!isFreeText(line, category) && isCatalogChoice(line.item)) {
    const catalogItemId = Number(line.item)
    const name = category?.items.find((i) => i.id === catalogItemId)?.name ?? ''
    return { productName: name, catalogItemId, quantity }
  }
  return { productName: collapseSpaces(line.productName), catalogItemId: null, quantity }
}

/**
 * Khóa nhận ra cùng một mặt hàng, giống `LineKey` ở backend: mặt hàng có sẵn so theo mã; hàng Other chỉ so
 * với hàng Other, theo tên đã bỏ khoảng trắng thừa, không phân biệt hoa/thường.
 */
function payloadKey(payload: Pick<LineInputPayload, 'productName' | 'catalogItemId'>): string {
  return payload.catalogItemId !== null
    ? `item:${payload.catalogItemId}`
    : `other:${collapseSpaces(payload.productName).toLowerCase()}`
}

/** Khóa của một dòng trên form; null nếu dòng chưa chọn mặt hàng hoặc chưa nhập tên. */
function lineKey(line: LineInput, category: ProductCategory | undefined): string | null {
  if (!category) return null
  if (isFreeText(line, category)) return line.productName.trim() ? payloadKey(toPayload(line, category)) : null
  return isCatalogChoice(line.item) ? `item:${line.item}` : null
}

/** Với mỗi dòng trùng mặt hàng với một dòng phía trên: số thứ tự (từ 1) của dòng đầu tiên. */
function duplicateOf(lines: LineInput[], category: ProductCategory | undefined): Map<number, number> {
  const first = new Map<string, number>()
  const result = new Map<number, number>()
  lines.forEach((line, index) => {
    const key = lineKey(line, category)
    if (key === null) return
    const seen = first.get(key)
    if (seen === undefined) first.set(key, index)
    else result.set(line.key, seen + 1)
  })
  return result
}

/**
 * Gộp các dòng cùng mặt hàng thành một dòng ở vị trí của dòng đầu tiên, cộng số lượng. Ưu tiên giữ dòng đã
 * lưu trên server (có id) để chỉ phải sửa số lượng; các dòng còn lại bị bỏ (dòng đã lưu sẽ bị xóa khi lưu).
 */
function mergeLines(lines: LineInput[], category: ProductCategory | undefined): LineInput[] {
  const groups = new Map<string, LineInput[]>()
  for (const line of lines) {
    const key = lineKey(line, category)
    if (key !== null) groups.set(key, [...(groups.get(key) ?? []), line])
  }
  const result: LineInput[] = []
  const done = new Set<string>()
  for (const line of lines) {
    const key = lineKey(line, category)
    if (key === null) {
      result.push({ ...line })
      continue
    }
    if (done.has(key)) continue
    done.add(key)
    const group = groups.get(key)!
    if (group.length === 1) {
      result.push({ ...line })
      continue
    }
    const kept = group.find((l) => l.id) ?? group[0]
    const total = group.reduce((sum, l) => sum + Number(l.quantity), 0)
    result.push({ ...kept, item: line.item, productName: line.productName, quantity: String(total) })
  }
  return result
}

/**
 * Gộp ngay trên form nhóm dòng cùng mặt hàng với dòng `key`, khi mọi dòng trong nhóm đã có số lượng hợp lệ
 * và tổng không vượt giới hạn. Trả về null nếu chưa gộp được; ngược lại trả danh sách mới và dòng được giữ.
 */
function mergeGroupOf(
  lines: LineInput[],
  key: number,
  category: ProductCategory | undefined,
): { lines: LineInput[]; kept: LineInput; position: number } | null {
  const line = lines.find((l) => l.key === key)
  const groupKey = line ? lineKey(line, category) : null
  if (groupKey === null) return null
  const group = lines.filter((l) => lineKey(l, category) === groupKey)
  if (group.length < 2) return null
  const quantities = group.map((l) => Number(l.quantity))
  if (quantities.some((q) => !isValidQuantity(q))) return null
  const total = quantities.reduce((sum, q) => sum + q, 0)
  if (total > QUANTITY_MAX) return null
  const first = group[0]
  const withId = group.find((l) => l.id)
  const kept: LineInput = { ...(withId ?? first), item: first.item, productName: first.productName, quantity: String(total) }
  const result: LineInput[] = []
  for (const l of lines) {
    if (l === first) result.push(kept)
    else if (!group.includes(l)) result.push(l)
  }
  return { lines: result, kept, position: result.indexOf(kept) + 1 }
}

function isValidQuantity(quantity: number): boolean {
  return Number.isInteger(quantity) && quantity >= 1
}

function validate(
  categoryCode: string,
  category: ProductCategory | undefined,
  reason: string,
  lines: LineInput[],
): FieldErrors | null {
  const errors: FieldErrors = { lines: {} }
  let hasError = false
  if (!categoryCode) {
    errors.category = 'Choose a category.'
    hasError = true
  }

  const trimmedReason = reason.trim()
  if (!trimmedReason) {
    errors.reason = 'Enter the reason for this purchase.'
    hasError = true
  } else if (trimmedReason.length > REASON_MAX_LENGTH) {
    errors.reason = `Reason must be at most ${REASON_MAX_LENGTH} characters.`
    hasError = true
  }

  for (const line of lines) {
    const lineErrors: { item?: string; productName?: string; quantity?: string } = {}
    if (!categoryCode) {
      lineErrors.item = 'Choose a category first.'
    } else if (isFreeText(line, category)) {
      const name = line.productName.trim()
      if (!name) lineErrors.productName = 'Enter the item name.'
      else if (name.length > PRODUCT_NAME_MAX_LENGTH)
        lineErrors.productName = `Item name must be at most ${PRODUCT_NAME_MAX_LENGTH} characters.`
    } else if (!isCatalogChoice(line.item)) {
      lineErrors.item = 'Choose an item, or Other to type a name.'
    }

    const quantity = Number(line.quantity)
    if (!line.quantity.trim()) lineErrors.quantity = 'Enter a quantity.'
    else if (!Number.isInteger(quantity) || quantity < 1 || quantity > QUANTITY_MAX)
      lineErrors.quantity = 'Quantity must be a whole number greater than 0.'

    if (lineErrors.item || lineErrors.productName || lineErrors.quantity) {
      errors.lines[line.key] = lineErrors
      hasError = true
    }
  }

  // Các dòng cùng mặt hàng được gộp khi lưu: tổng số lượng cũng phải nằm trong giới hạn.
  const totals = new Map<string, { first: number; total: number }>()
  for (const line of lines) {
    const key = lineKey(line, category)
    const quantity = Number(line.quantity)
    if (key === null || !Number.isInteger(quantity)) continue
    const entry = totals.get(key)
    if (entry) entry.total += quantity
    else totals.set(key, { first: line.key, total: quantity })
  }
  for (const { first, total } of totals.values()) {
    if (total > QUANTITY_MAX && !errors.lines[first]?.quantity) {
      errors.lines[first] = { ...errors.lines[first], quantity: 'The combined quantity of this item is too large.' }
      hasError = true
    }
  }

  return hasError ? errors : null
}

interface RequestFormProps {
  /** Đề xuất đang sửa (Draft hoặc Returned); không truyền nghĩa là tạo mới. */
  initial?: RequestDetail
}

/**
 * Form đề xuất của Requester, dùng cho cả tạo mới và sửa (Draft/Returned).
 * Các dòng cùng mặt hàng được gộp thành một dòng và cộng số lượng khi lưu (backend cũng gộp như vậy).
 * Khi lưu, form so sánh với dữ liệu đã lưu trên server và chỉ gửi phần thay đổi: tạo đề xuất
 * (nếu chưa có), sửa lý do, xóa/sửa/thêm dòng hàng, rồi gửi duyệt nếu chọn Submit. API chưa có
 * endpoint lưu một lần, nên nếu lỗi giữa chừng, phần đã lưu được ghi nhận và lần bấm sau chỉ làm
 * tiếp phần còn thiếu.
 */
export function RequestForm({ initial }: RequestFormProps) {
  const navigate = useNavigate()
  const isReturned = initial?.status === 'Returned'
  const isDraft = initial?.status === 'Draft'

  const [categoriesState, reloadCategories] = useCategories()
  const categories = categoriesState.kind === 'ready' ? categoriesState.categories : []
  const [categoryCode, setCategoryCode] = useState(initial?.categoryCode ?? '')
  const category = categories.find((c) => c.code === categoryCode)
  const [reason, setReason] = useState(initial?.reason ?? '')
  const [lines, setLines] = useState<LineInput[]>(() =>
    initial && initial.lines.length > 0 ? toLineInputs(initial) : [emptyLine()],
  )
  const [errors, setErrors] = useState<FieldErrors>({ lines: {} })
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [saving, setSaving] = useState<SaveMode | 'delete' | null>(null)
  const [confirm, setConfirm] = useState<Confirm>(null)
  const baselineRef = useRef<Baseline | null>(initial ? toBaseline(initial) : null)
  const busyRef = useRef(false)
  const [mergeNotice, setMergeNotice] = useState<string | null>(null)

  const busy = saving !== null
  const duplicates = duplicateOf(lines, category)
  const cancelTo = initial ? `/requester/requests/${initial.id}` : '/requester/requests'
  const submitLabel = isReturned ? 'Resubmit' : 'Submit'

  function updateLine(key: number, changes: Partial<Pick<LineInput, 'item' | 'productName' | 'quantity'>>) {
    setLines((current) => current.map((l) => (l.key === key ? { ...l, ...changes } : l)))
  }

  /** Đổi danh mục; nếu đã chọn mặt hàng có sẵn thì hỏi trước vì các lựa chọn đó sẽ bị xóa. */
  function handleCategoryChange(code: string) {
    if (code === categoryCode) return
    if (lines.some((l) => isCatalogChoice(l.item))) setConfirm({ kind: 'category', code })
    else applyCategory(code)
  }

  function applyCategory(code: string) {
    setCategoryCode(code)
    setErrors((current) => ({ ...current, category: undefined, lines: {} }))
    // Mặt hàng có sẵn của danh mục cũ không còn hợp lệ: bỏ lựa chọn để Requester chọn lại. Khi lưu,
    // danh mục và toàn bộ mặt hàng được gửi một lần (xem `save`).
    // Tên đã tự nhập (dưới danh mục Other) được giữ thành dòng Other của danh mục mới.
    setLines((current) =>
      current.map((l) => {
        if (isCatalogChoice(l.item)) return { ...l, id: undefined, key: nextKey++, item: '' }
        if (l.item === '' && l.productName.trim()) return { ...l, item: OTHER_ITEM }
        return l
      }),
    )
  }

  /** Rời khỏi một dòng: nếu dòng trùng mặt hàng với dòng khác thì gộp ngay và báo cho Requester. */
  function handleRowBlur(event: FocusEvent<HTMLDivElement>, key: number) {
    if (event.currentTarget.contains(event.relatedTarget as Node | null)) return
    const merged = mergeGroupOf(lines, key, category)
    if (!merged) return
    setLines(merged.lines)
    setErrors((current) => ({ ...current, lines: {} }))
    const name = toPayload(merged.kept, category).productName
    setMergeNotice(`Combined ${name} into line ${merged.position}: quantity is now ${merged.kept.quantity}.`)
  }

  function removeLine(key: number) {
    setLines((current) => current.filter((l) => l.key !== key))
  }

  /** Kiểm tra form; trả về true nếu hợp lệ. */
  function checkForm(): boolean {
    const found = validate(categoryCode, category, reason, lines)
    setErrors(found ?? { lines: {} })
    setSubmitError(found ? 'Please fix the highlighted fields.' : null)
    return !found
  }

  function handleSaveDraft(event: FormEvent) {
    event.preventDefault()
    if (busyRef.current || !checkForm()) return
    void save('draft')
  }

  function handleSubmitClick() {
    if (busyRef.current || !checkForm()) return
    setConfirm('submit')
  }

  async function save(mode: SaveMode) {
    if (busyRef.current) return
    busyRef.current = true
    setSaving(mode)
    setSubmitError(null)

    // Làm trên bản sao (đã gộp các dòng cùng mặt hàng) để gán id cho dòng mới ngay khi lưu xong từng dòng.
    const work = mergeLines(lines, category)
    const syncLines = () => setLines(work.map((l) => ({ ...l })))
    let changed = false

    try {
      let base = baselineRef.current
      const trimmedReason = reason.trim()

      if (!base) {
        base = toBaseline(await createRequest(trimmedReason, categoryCode))
        baselineRef.current = base
        changed = true
      }

      // Sửa một dòng thành mặt hàng mà dòng đã lưu khác đang giữ (ví dụ đổi chéo hai dòng): sửa từng dòng sẽ
      // làm backend gộp giữa chừng, nên lưu toàn bộ mặt hàng một lần như khi đổi danh mục.
      const savedKeys = new Map([...base.lines].map(([lineId, payload]) => [lineId, payloadKey(payload)]))
      const crossEdit = work.some((line) => {
        if (!line.id) return false
        const key = payloadKey(toPayload(line, category))
        if (key === savedKeys.get(line.id)) return false
        return work.some((other) => other.id && other.id !== line.id && savedKeys.get(other.id) === key)
      })

      if (base.categoryCode !== categoryCode || crossEdit) {
        // Đổi danh mục: lưu danh mục và toàn bộ mặt hàng trong một lần gọi (một giao dịch ở backend).
        // Nếu lỗi, đề xuất trên server giữ nguyên danh mục và mặt hàng cũ, form giữ những gì đang nhập
        // để bấm lưu lại.
        const updated = await changeCategory(
          base.id,
          { categoryCode, lines: work.map((l) => toPayload(l, category)) },
          base.version,
        )
        base = toBaseline(updated)
        baselineRef.current = base
        work.splice(0, work.length, ...toLineInputs(updated))
        changed = true
      }

      const keptIds = new Set(work.map((l) => l.id).filter(Boolean))
      for (const lineId of [...base.lines.keys()]) {
        if (keptIds.has(lineId)) continue
        const updated = await deleteRequestLine(base.id, lineId, base.version)
        base.version = updated.version
        base.lines.delete(lineId)
        changed = true
      }

      if (base.reason !== trimmedReason || base.categoryCode !== categoryCode) {
        const updated = await editRequest(base.id, { reason: trimmedReason, categoryCode }, base.version)
        base.version = updated.version
        base.reason = updated.reason
        base.categoryCode = updated.categoryCode
        changed = true
      }

      for (const line of work) {
        const payload = toPayload(line, category)
        if (line.id) {
          const saved = base.lines.get(line.id)
          if (
            saved &&
            saved.productName === payload.productName &&
            saved.catalogItemId === payload.catalogItemId &&
            saved.quantity === payload.quantity
          )
            continue
          const updated = await editRequestLine(base.id, line.id, payload, base.version)
          base.version = updated.version
          base.lines.set(line.id, payload)
        } else {
          const updated = await addRequestLine(base.id, payload, base.version)
          base.version = updated.version
          const added = updated.lines.find((l) => !base!.lines.has(l.id))
          if (added) {
            line.id = added.id
            base.lines.set(added.id, payload)
          }
        }
        changed = true
      }
      syncLines()

      if (mode === 'submit') {
        await submitRequest(base.id, base.version)
        navigate('/requester/requests', {
          state: {
            notice: isReturned ? 'Request resubmitted for approval.' : 'Request submitted for approval.',
          },
        })
        return
      }

      if (initial) {
        navigate(`/requester/requests/${base.id}`, {
          state: { notice: changed ? 'Changes saved.' : 'No changes to save.' },
        })
      } else {
        navigate('/requester/requests', { state: { notice: 'Draft saved.' } })
      }
    } catch (err) {
      syncLines()
      const message =
        err instanceof ApiError ? err.message : mode === 'submit' ? 'Could not submit.' : 'Could not save.'
      const detail = changed
        ? ` Some changes were saved before the error. Click ${mode === 'submit' ? submitLabel : 'Save'} again to finish.`
        : ''
      setSubmitError(message + detail)
    } finally {
      busyRef.current = false
      setSaving(null)
    }
  }

  async function handleDelete() {
    const base = baselineRef.current
    if (!base || busyRef.current) return
    busyRef.current = true
    setSaving('delete')
    setSubmitError(null)
    try {
      await deleteDraft(base.id, base.version)
      navigate('/requester/requests', { state: { notice: 'Draft deleted.' } })
    } catch (err) {
      setSubmitError(err instanceof ApiError ? err.message : 'Could not delete the draft.')
    } finally {
      busyRef.current = false
      setSaving(null)
    }
  }

  return (
    <>
      <form className="request-form" onSubmit={handleSaveDraft} noValidate>
        <div className="field">
          <label htmlFor="category">
            Category <span className="required">*</span>
          </label>
          <select
            id="category"
            value={categoryCode}
            onChange={(e) => handleCategoryChange(e.target.value)}
            disabled={busy || categoriesState.kind !== 'ready'}
            aria-invalid={errors.category ? true : undefined}
            aria-describedby="category-hint"
          >
            <option value="">{categoriesState.kind === 'loading' ? 'Loading…' : 'Select category'}</option>
            {categories.map((c) => (
              <option key={c.code} value={c.code}>
                {c.name}
              </option>
            ))}
          </select>
          <div className="field-meta" id="category-hint">
            {errors.category ? (
              <span className="error">{errors.category}</span>
            ) : category?.isOther ? (
              <span className="muted">Type the name of each item below.</span>
            ) : (
              <span className="muted">One category per request. Items you cannot find can be added as Other.</span>
            )}
          </div>
          {categoriesState.kind === 'error' && (
            <div className="notice error" role="alert">
              <span>Could not load categories.</span>
              <button type="button" className="secondary" onClick={reloadCategories}>
                Try again
              </button>
            </div>
          )}
        </div>

        <div className="field">
          <label htmlFor="reason">
            Reason for purchase <span className="required">*</span>
          </label>
          <textarea
            id="reason"
            rows={3}
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            maxLength={REASON_MAX_LENGTH}
            disabled={busy}
            aria-invalid={errors.reason ? true : undefined}
            aria-describedby="reason-hint"
            placeholder="e.g. Restock office supplies for December"
          />
          <div className="field-meta" id="reason-hint">
            {errors.reason ? <span className="error">{errors.reason}</span> : <span />}
            <span className="muted">
              {reason.trim().length}/{REASON_MAX_LENGTH}
            </span>
          </div>
        </div>

        <fieldset className="lines">
          <legend>
            Items <span className="required">*</span>
          </legend>
          <div className="line-header" aria-hidden="true">
            <span>Item</span>
            <span>Quantity</span>
            <span />
          </div>
          {lines.map((line, index) => {
            const lineErrors = errors.lines[line.key] ?? {}
            return (
              <div className="line-row" key={line.key} onBlur={(e) => handleRowBlur(e, line.key)}>
                <div>
                  {(() => {
                    const nameInput = category && isFreeText(line, category) && (
                      <input
                        aria-label={`Item ${index + 1} name`}
                        value={line.productName}
                        onChange={(e) => updateLine(line.key, { productName: e.target.value })}
                        maxLength={PRODUCT_NAME_MAX_LENGTH}
                        disabled={busy}
                        aria-invalid={lineErrors.productName ? true : undefined}
                        placeholder={category.isOther ? 'e.g. Plant pot' : 'Type the item name'}
                      />
                    )
                    // Danh mục Other: chỉ có ô nhập tên.
                    if (category?.isOther) return nameInput
                    const isOther = line.item === OTHER_ITEM
                    const select = (
                      <select
                        aria-label={`Item ${index + 1}`}
                        className={isOther ? 'item-other-select' : undefined}
                        value={category ? line.item : ''}
                        onChange={(e) => {
                          updateLine(line.key, { item: e.target.value as ItemChoice })
                          setErrors((current) => ({ ...current, lines: { ...current.lines, [line.key]: {} } }))
                        }}
                        disabled={busy || !category}
                        aria-invalid={lineErrors.item ? true : undefined}
                      >
                        <option value="">{category ? 'Select item' : 'Choose a category first'}</option>
                        {category?.items.map((i) => (
                          <option key={i.id} value={i.id}>
                            {i.name}
                          </option>
                        ))}
                        {category && <option value={OTHER_ITEM}>{isOther ? 'Other:' : 'Other (type a name)'}</option>}
                      </select>
                    )
                    // Chọn Other ở ô Item: "Other:" và ô nhập tên nằm cùng một dòng.
                    return isOther ? (
                      <div className="item-other">
                        {select}
                        {nameInput}
                      </div>
                    ) : (
                      select
                    )
                  })()}
                  {lineErrors.item && <span className="error">{lineErrors.item}</span>}
                  {lineErrors.productName && <span className="error">{lineErrors.productName}</span>}
                  {duplicates.has(line.key) && !lineErrors.item && !lineErrors.productName && (
                    <span className="field-hint line-merge-hint">
                      Same item as line {duplicates.get(line.key)}. It will be combined into that line when you enter a
                      quantity and leave this row.
                    </span>
                  )}
                </div>
                <div>
                  <input
                    aria-label={`Item ${index + 1} quantity`}
                    type="number"
                    inputMode="numeric"
                    min={1}
                    step={1}
                    value={line.quantity}
                    onChange={(e) => updateLine(line.key, { quantity: e.target.value })}
                    disabled={busy}
                    aria-invalid={lineErrors.quantity ? true : undefined}
                  />
                  {lineErrors.quantity && <span className="error">{lineErrors.quantity}</span>}
                </div>
                <button
                  type="button"
                  className="icon-button danger"
                  onClick={() => removeLine(line.key)}
                  disabled={busy || lines.length === 1}
                  aria-label={`Remove item ${index + 1}`}
                  title="Remove item"
                >
                  <Trash2 size={18} aria-hidden="true" />
                </button>
              </div>
            )
          })}
          <p className="field-hint line-merge-hint" role="status">
            {mergeNotice}
          </p>
          <button
            type="button"
            className="secondary icon-text"
            onClick={() => setLines((current) => [...current, emptyLine()])}
            disabled={busy}
          >
            <Plus size={16} aria-hidden="true" />
            Add item
          </button>
        </fieldset>

        {submitError && (
          <div className="notice error" role="alert">
            <span>{submitError}</span>
          </div>
        )}

        <div className="form-actions">
          {isDraft && (
            <button
              type="button"
              className="danger-outline icon-text push-left"
              onClick={() => setConfirm('delete')}
              disabled={busy}
            >
              <Trash2 size={16} aria-hidden="true" />
              {saving === 'delete' ? 'Deleting…' : 'Delete draft'}
            </button>
          )}
          <Link to={cancelTo} className="link-button">
            Cancel
          </Link>
          <button type="submit" className="secondary icon-text" disabled={busy}>
            <Save size={16} aria-hidden="true" />
            {saving === 'draft' ? 'Saving…' : isReturned ? 'Save changes' : 'Save Draft'}
          </button>
          <button type="button" className="icon-text" onClick={handleSubmitClick} disabled={busy}>
            <Send size={16} aria-hidden="true" />
            {saving === 'submit' ? 'Submitting…' : submitLabel}
          </button>
        </div>
      </form>

      <ConfirmDialog
        open={confirm === 'submit'}
        title={isReturned ? 'Resubmit this request?' : 'Submit this request?'}
        confirmLabel={isReturned ? 'Yes, resubmit' : 'Yes, submit'}
        onConfirm={() => {
          setConfirm(null)
          void save('submit')
        }}
        onCancel={() => setConfirm(null)}
      >
        <p>Are you sure you want to {isReturned ? 'resubmit' : 'submit'} this request for approval?</p>
        <p className="muted">
          After submitting, you cannot edit it unless the approver returns it to you.
        </p>
      </ConfirmDialog>

      <ConfirmDialog
        open={typeof confirm === 'object' && confirm !== null}
        title="Change the category?"
        confirmLabel="Yes, change category"
        onConfirm={() => {
          if (typeof confirm === 'object' && confirm !== null) applyCategory(confirm.code)
          setConfirm(null)
        }}
        onCancel={() => setConfirm(null)}
      >
        <p>Items picked from {category?.name ?? 'the current category'} will be cleared.</p>
        <p className="muted">Quantities and items typed as Other are kept. Choose the items again from the new category.</p>
      </ConfirmDialog>

      <ConfirmDialog
        open={confirm === 'delete'}
        title="Delete this draft?"
        confirmLabel="Yes, delete draft"
        danger
        onConfirm={() => {
          setConfirm(null)
          void handleDelete()
        }}
        onCancel={() => setConfirm(null)}
      >
        <p>Are you sure you want to delete this draft?</p>
        <p className="muted">It will be removed from your requests. This cannot be undone.</p>
      </ConfirmDialog>
    </>
  )
}
