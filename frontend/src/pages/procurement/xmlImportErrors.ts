import { ApiError } from '../../api/client'

const FIELD_NAMES: Record<string, string> = {
  supplier: 'supplier',
  validUntil: 'valid-until date',
  issuedDate: 'issued date',
  currency: 'currency',
  quantity: 'quantity',
  unitPrice: 'unit price',
  taxRate: 'tax rate',
  lines: 'quotation lines',
  summary: 'price summary',
}

function friendlyDetail(raw: string): string {
  const line = raw.match(/Line (\d+)/)?.[1]
  const prefix = line ? `Line ${line}: ` : ''
  const expected = raw.match(/(?:possible elements expected|Expected is)[^:]*:\s*'([^']+)'/i)?.[1]

  if (expected) {
    const name = FIELD_NAMES[expected] ?? expected
    return `${prefix}The ${name} field is missing or out of order. Add it in the correct place in the XML file.`
  }
  if (/validUntil.*(?:Date value|xs:date|date')/i.test(raw))
    return `${prefix}The valid-until date must use YYYY-MM-DD, for example 2027-12-31.`
  if (/issuedDate.*(?:Date value|xs:date|date')/i.test(raw))
    return `${prefix}The issued date must use YYYY-MM-DD, for example 2026-12-16.`
  if (/quantity.*(?:PositiveInteger|positiveInteger|greater than '0')/i.test(raw))
    return `${prefix}Quantity must be a whole number greater than zero.`
  if (/unitPrice.*(?:minExclusive|greater than '0')/i.test(raw))
    return `${prefix}Unit price must be greater than zero.`
  if (/taxRate.*(?:maxInclusive|maximum value)/i.test(raw))
    return `${prefix}Tax rate must be between 0% and 100%.`
  if (/currency.*(?:pattern|not accepted)/i.test(raw))
    return `${prefix}Currency must be a three-letter code. This system accepts VND.`

  const total = raw.match(/summary\.grandTotal\s+([\d.]+)\s+!= expected\s+([\d.]+)/)
  if (total)
    return `Grand total is ${total[1]} VND, but it should be ${total[2]} VND. Recalculate the item prices, tax, and delivery fee.`
  if (/summary\.subtotal.*!=/i.test(raw))
    return 'Subtotal does not match the sum of the item prices. Recalculate the quotation summary.'
  if (/summary\.taxAmount.*!=/i.test(raw))
    return 'Total tax does not match the item prices and tax rate. Recalculate the quotation summary.'
  if (/summary\.shippingFee.*!=/i.test(raw))
    return 'The delivery fee in the summary must match the delivery section.'
  if (/lineSubtotal.*!= expected/i.test(raw))
    return 'An item subtotal does not match its quantity multiplied by unit price.'
  if (/lineTaxAmount.*!= expected/i.test(raw))
    return 'An item tax amount does not match its subtotal and tax rate.'
  if (/XML requestId does not match|Expected requestId/i.test(raw))
    return 'The request ID in the XML file does not match this purchase request.'
  if (/validUntil cannot be in the past/i.test(raw))
    return 'This quotation has expired. Choose a future valid-until date.'
  if (/Supplier code .* does not exist/i.test(raw))
    return 'The supplier code in the XML file was not found. Choose an existing supplier.'
  if (/does not belong to this purchase request|does not match a remaining approved request line|Expected \d+ quotation lines/i.test(raw))
    return 'The items or quantities in the XML file do not match this purchase request.'

  const invalidField = raw.match(/:([A-Za-z][\w-]*)' element is invalid/i)?.[1]
  if (invalidField)
    return `${prefix}The ${FIELD_NAMES[invalidField] ?? invalidField} value is invalid. Check its format and allowed range.`

  return `${prefix}The XML file contains an invalid value or structure. Check its required fields and calculations.`
}

export function xmlImportError(err: unknown): { message: string; details: string[] } {
  if (!(err instanceof ApiError))
    return { message: 'Could not import the XML file. Please try again.', details: [] }
  if (err.status === 409)
    return { message: 'This request cannot accept the quotation now. Refresh the page and check its status and saved quotations.', details: [] }
  if (err.status !== 400)
    return { message: err.message, details: [] }
  return {
    message: 'Could not import this quotation. Please check the XML file:',
    details: err.details.length > 0
      ? [...new Set(err.details.map(friendlyDetail))]
      : ['Check the required fields, dates, quantities, and totals, then try again.'],
  }
}
