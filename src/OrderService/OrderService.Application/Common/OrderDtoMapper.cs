using OrderService.Application.Contracts;
using OrderService.Domain.Entities;

namespace OrderService.Application.Common;

public static class OrderDtoMapper
{
    public static OrderDto Map(Order order) =>
        new OrderDto(
            order.Id,
            order.CustomerId,
            order.CreatedAt, //   DateTimeOffset
            order.Status,    //   OrderStatus
            order.Items.Select(i => new OrderItemDto(i.ProductId, i.Quantity)).ToList()
        );
}