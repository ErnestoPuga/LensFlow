using LensFlow.Domain.Sales;

namespace LensFlow.Api.Contracts.Orders;

public static class OrderResponseFactory
{
    public static OrderResponse Create(
        SalesOrder order)
    {
        var patientName = order.Patient is null
            ? null
            : string.Join(
                " ",
                new[]
                {
                    order.Patient.FirstName,
                    order.Patient.LastName,
                    order.Patient.SecondLastName
                }
                .Where(value => !string.IsNullOrWhiteSpace(value)));

        return new OrderResponse(
            order.Id,
            order.Folio,
            order.QuotationId,
            order.Origin.ToString(),
            order.OpticalCustomerId,
            order.OpticalCustomer.Code,
            order.OpticalCustomer.TradeName,
            order.PatientId,
            patientName,
            order.OrderDate,
            order.Status.ToString(),
            order.DiscountPercentApplied,
            order.CreditEnabledApplied,
            order.CreditDaysApplied,
            order.CreditLimitApplied,
            order.Subtotal,
            order.DiscountAmount,
            order.TaxAmount,
            order.Total,
            order.Notes,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            order.ConfirmedAtUtc,
            order.CancelledAtUtc,
            order.Items.Select(item => new OrderItemResponse(
                item.Id,
                item.ProductId,
                item.ItemCode,
                item.Description,
                item.Quantity,
                item.UnitPrice,
                item.TaxRate,
                item.Subtotal,
                item.TaxAmount,
                item.Total)).ToArray());
    }
}
