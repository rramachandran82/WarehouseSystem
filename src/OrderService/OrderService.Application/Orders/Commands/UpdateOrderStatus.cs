using FluentValidation;
using MediatR;
using OrderService.Application.Abstractions;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Mapping;
using OrderService.Domain.Entities;

namespace OrderService.Application.Orders.Commands;

public  record UpdateOrderStatusCommand(Guid OrderId, OrderStatus Status) : IRequest<OrderDto?>;

public  class UpdateOrderStatusValidator : AbstractValidator<UpdateOrderStatusCommand>
{
    public UpdateOrderStatusValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public  class UpdateOrderStatusHandler(IOrderRepository repo) : IRequestHandler<UpdateOrderStatusCommand, OrderDto?>
{
    public async Task<OrderDto?> Handle(UpdateOrderStatusCommand request, CancellationToken ct)
    {
        var order = await repo.GetAsync(request.OrderId, ct);
        if (order is null) return null;



        order.SetStatus(request.Status);
        await repo.UpdateAsync(order, ct);


        await repo.SaveChangesAsync(ct);

        return order.ToDto();
    }
}
