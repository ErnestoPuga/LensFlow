# Sales History API

Base route: `/api/v1/sales-history`

Both endpoints use the existing Identity cookie and require the independent
`SalesHistory.View` permission. Queries are read-only and do not create audit
records.

| Method | Route | Result |
| --- | --- | --- |
| `GET` | `/api/v1/sales-history` | Returns real commercial operations based on `SalesOrders`. |
| `GET` | `/api/v1/sales-history/{orderId}` | Returns the existing `OrderResponse` detail or `ORDER_NOT_FOUND`. |

Unconverted quotations are not part of the history. Orders created from a
quotation, direct sales and cancelled orders are included.

## List filters

All filters are optional and can be combined:

- `from=yyyy-MM-dd`: inclusive starting order date.
- `to=yyyy-MM-dd`: inclusive ending order date.
- `customerId={guid}`.
- `patientId={guid}`.
- `origin=Quotation|DirectSale`.
- `status=Draft|Confirmed|InProduction|Ready|Delivered|Cancelled`.
- `search={text}`: searches order folio, quotation folio, customer code,
  customer trade name and patient name.

Without filters, results are ordered by order date descending and creation
timestamp descending. The list omits order items; use the detail endpoint when
they are required.

## Validation errors

| Code | Condition |
| --- | --- |
| `INVALID_DATE_RANGE` | `from` is after `to`. |
| `INVALID_ORDER_ORIGIN` | `origin` is not a supported value. |
| `INVALID_ORDER_STATUS` | `status` is not a supported value. |
| `ORDER_NOT_FOUND` | The requested detail does not exist. |
