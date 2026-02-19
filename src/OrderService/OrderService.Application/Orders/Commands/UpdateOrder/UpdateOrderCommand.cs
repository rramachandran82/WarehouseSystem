using MediatR;
using OrderService.Application.Contracts;

namespace OrderService.Application.Orders.Commands.UpdateOrder;

public sealed record UpdateOrderCommand(
    Guid OrderId,
    string RequesterRole,
    string? RequesterCustomerId,
    UpdateOrderRequest Request
) : IRequest<OrderDto?>;