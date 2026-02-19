using MediatR;
using OrderService.Application.Abstractions;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Mapping;

namespace OrderService.Application.Orders.Queries;

public  record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDto?>;

public  class GetOrderByIdHandler(IOrderRepository repo) : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    public async Task<OrderDto?> Handle(GetOrderByIdQuery request, CancellationToken ct)
    {
        var order = await repo.GetAsync(request.OrderId, ct);




        return order?.ToDto();
    }
}
