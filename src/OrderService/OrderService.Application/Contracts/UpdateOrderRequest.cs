namespace OrderService.Application.Contracts;

public sealed record UpdateOrderRequest(List<OrderItemRequest> Items);

public sealed record UpdateOrderItemDto(Guid ProductId, int Quantity);