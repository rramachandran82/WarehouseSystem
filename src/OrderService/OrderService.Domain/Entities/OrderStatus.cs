namespace OrderService.Domain.Entities;

public enum OrderStatus
{
    Pending = 0,
    Processed = 1,
    Shipped = 2,
    Canceled = 3
}
