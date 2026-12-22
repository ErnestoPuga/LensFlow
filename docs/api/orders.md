# Orders API

Base route: `/api/v1/orders`

Authentication uses the existing LensFlow Identity cookie. Authorization is
permission-based.

| Method | Route | Permission | Result |
| --- | --- | --- | --- |
| `GET` | `/api/v1/orders` | `Orders.View` | Lists orders with customer, patient, commercial snapshot, totals and items. |
| `GET` | `/api/v1/orders/{id}` | `Orders.View` | Returns one order or `ORDER_NOT_FOUND`. |
| `POST` | `/api/v1/orders/from-quotation/{quotationId}` | `Orders.Manage` | Converts an accepted quotation into a confirmed order. |
| `POST` | `/api/v1/orders/direct-sale` | `Orders.Manage` | Creates a confirmed direct-sale order without a quotation. |
| `PATCH` | `/api/v1/orders/{id}/status` | `Orders.Manage` | Applies an allowed Sales transition. |

## Direct sale

Request body:

```json
{
  "opticalCustomerId": "00000000-0000-0000-0000-000000000000",
  "patientId": null,
  "orderDate": "2026-12-21",
  "notes": "Optional notes",
  "items": [
    {
      "productId": null,
      "itemCode": "EXTRA-01",
      "description": "Manual item",
      "quantity": 1,
      "unitPrice": 100,
      "taxRate": 16
    }
  ]
}
```

The created order has `Origin = DirectSale`, no quotation, and status
`Confirmed`. Current active commercial conditions are stored as a historical
snapshot. For catalog-backed items, code, description, unit price and tax rate
are always resolved from the active server catalog; corresponding request
values are ignored. Manual items are validated from the request.

Customer, patient and catalog validation may return:

- `CUSTOMER_NOT_FOUND` or `CUSTOMER_INACTIVE`.
- `PATIENT_NOT_FOUND`, `PATIENT_INACTIVE` or `PATIENT_CUSTOMER_MISMATCH`.
- `CATALOG_ITEM_NOT_FOUND`.
- `INVALID_ITEM_QUANTITY`, `INVALID_ITEM_PRICE` or
  `INVALID_ITEM_TAX_RATE`.

Order and item inserts are committed in one transaction. Creation is recorded
by the existing audit pipeline.

## Quotation conversion

Conversion copies the quotation snapshot and all its items without consulting
current catalog prices or commercial conditions. Creation of the order,
creation of its items and the quotation status change to `ConvertedToOrder`
are committed in one database transaction.

Possible business errors:

- `QUOTATION_NOT_FOUND` — `404 Not Found`.
- `QUOTATION_NOT_ACCEPTED` — `409 Conflict`.
- `QUOTATION_ALREADY_CONVERTED` — `409 Conflict`.

## Status update

Request body:

```json
{
  "status": "Cancelled"
}
```

Allowed transitions:

- `Draft` to `Confirmed`.
- `Draft` to `Cancelled`.
- `Confirmed` to `Cancelled`.

Production and logistics transitions are intentionally not exposed by this
controller. Invalid transitions return `INVALID_STATUS_TRANSITION` with
`409 Conflict`.
