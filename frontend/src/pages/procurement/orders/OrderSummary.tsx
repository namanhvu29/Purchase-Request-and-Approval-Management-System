import { formatMoney } from '../../../utils/format'

export interface SummaryLine {
  key: string
  name: string
  quantity: number
  unitPrice: number | null
}

interface Props {
  supplierName: string
  supplierFacts: [string, string][]
  lines: SummaryLine[]
  totals: { subtotal: number; taxAmount: number; shippingFee: number; grandTotal: number }
}

/** Mặt hàng (số lượng, đơn giá, thành tiền), nhà cung cấp và tổng tiền; dùng cho form tạo đơn và chi tiết đơn. */
export function OrderSummary({ supplierName, supplierFacts, lines, totals }: Props) {
  return (
    <div className="review-top">
      <div className="panel-card">
        <div className="panel-head">
          <h3>Items</h3>
        </div>
        <div className="table-wrap flush-table">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Item</th>
                  <th scope="col" className="num">Quantity</th>
                  <th scope="col" className="num">Unit price</th>
                  <th scope="col" className="num">Amount</th>
                </tr>
              </thead>
              <tbody>
                {lines.map((l) => (
                  <tr key={l.key}>
                    <td>{l.name}</td>
                    <td className="num">{l.quantity}</td>
                    <td className="num">{l.unitPrice === null ? '—' : formatMoney(l.unitPrice)}</td>
                    <td className="num">{l.unitPrice === null ? '—' : formatMoney(l.unitPrice * l.quantity)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
        </div>
      </div>

      <div className="panel-card">
        <div className="panel-head">
          <h3>Supplier</h3>
        </div>
        <div className="panel-body">
          <dl className="request-facts">
            <dt>Supplier</dt>
            <dd>
              <strong>{supplierName}</strong>
            </dd>
            {supplierFacts.map(([label, value]) => (
              <div key={label} className="fact-pair">
                <dt>{label}</dt>
                <dd>{value}</dd>
              </div>
            ))}
          </dl>
          <dl className="budget-figures order-totals">
            <div>
              <dt>Subtotal</dt>
              <dd>{formatMoney(totals.subtotal)}</dd>
            </div>
            <div>
              <dt>Tax</dt>
              <dd>{formatMoney(totals.taxAmount)}</dd>
            </div>
            <div>
              <dt>Delivery fee</dt>
              <dd>{formatMoney(totals.shippingFee)}</dd>
            </div>
            <div className="order-total">
              <dt>Total</dt>
              <dd>{formatMoney(totals.grandTotal)}</dd>
            </div>
          </dl>
        </div>
      </div>
    </div>
  )
}
