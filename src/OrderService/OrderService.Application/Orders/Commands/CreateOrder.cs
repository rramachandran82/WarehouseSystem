using FluentValidation;
using MediatR;
using OrderService.Application.Abstractions;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Mapping;
using OrderService.Domain.Entities;

namespace OrderService.Application.Orders.Commands;

/*CreateOrderCommand + CreateOrderHandler implements core orchestration:
1.	For each item, call inventory GetProductAsync to confirm existence/stock 2.	Persist order to OrderDb(in-memory)
3.	Call inventory AdjustQuantityAsync with negative change to deduct stock 4.	If deduction fails, mark order Canceled and persist that status
    */

public  record CreateOrderCommand(string CustomerId, CreateOrderRequest Request) : IRequest<OrderDto>;

public  class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();



        RuleFor(x => x.Request.Items).NotNull().Must(i => i.Count > 0).WithMessage("Orders must contain at least one item.");



        RuleForEach(x => x.Request.Items).ChildRules(items =>
        {
            items.RuleFor(i => i.ProductId).NotEmpty();
            items.RuleFor(i => i.Quantity).GreaterThan(0);
        });
    }
}

public class CreateOrderHandler(
    IOrderRepository repo,
    IInventoryClient inventory,
    IStockReservationEnqueuer stockEnqueuer
) : IRequestHandler<CreateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        var orderId = Guid.NewGuid();

        // Validate stock availability (do NOT deduct yet)
        foreach (var item in request.Request.Items)
        {
            var product = await inventory.GetProductAsync(item.ProductId, ct);



            if (product is null)
                throw new KeyNotFoundException($"ProductId {item.ProductId} does not exist.");


            //if (product is null)
            //    throw new InvalidOperationException($"ProductId {item.ProductId} does not exist.");

            if (item.Quantity > product.Quantity)
                throw new InvalidOperationException($"Insufficient stock for ProductId {item.ProductId}.");
        }

        // Create order (persist first)
        var orderItems = request.Request.Items.Select(i => new OrderItem(i.ProductId, i.Quantity));
        var order = new Order(orderId, request.CustomerId, orderItems);



        await repo.AddAsync(order, ct);
        await repo.SaveChangesAsync(ct);

        // Deduct stock  after order is created
        // true will be returned -  async: enqueue stock deduction after order is successfully created.
        // Any failure will be handled by background worker (it will cancel the order).
        var items = request.Request.Items
            .Select(i => new StockReservationItem(i.ProductId, i.Quantity))
            .ToList();

        await stockEnqueuer.EnqueueAsync(new StockReservationWorkItem(orderId, items), ct);

        return order.ToDto();
    }
}

