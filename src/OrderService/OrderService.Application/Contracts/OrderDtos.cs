using OrderService.Domain.Entities;

namespace OrderService.Application.Contracts;

public  record OrderItemRequest(Guid ProductId, int Quantity);

public  record CreateOrderRequest(List<OrderItemRequest> Items);

public  record UpdateOrderStatusRequest(OrderStatus Status);




public  record OrderItemDto(Guid ProductId, int Quantity);

public  record OrderDto(Guid Id, string CustomerId, DateTimeOffset CreatedAt, OrderStatus Status, IReadOnlyList<OrderItemDto> Items);
