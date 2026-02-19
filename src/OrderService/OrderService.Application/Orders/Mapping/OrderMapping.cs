using OrderService.Application.Contracts;
using OrderService.Domain.Entities;

namespace OrderService.Application.Orders.Mapping;

public static class OrderMapping
{
    public static OrderDto ToDto(this Order o)
        => new(o.Id, o.CustomerId, o.CreatedAt, o.Status, o.Items.Select(i => new OrderItemDto(i.ProductId, i.Quantity)).ToList());
}
