namespace LensFlow.Domain.Sales;

public enum QuotationStatus
{
    Draft = 1,
    Sent = 2,
    Accepted = 3,
    Rejected = 4,
    Cancelled = 5,
    ConvertedToOrder = 6
}