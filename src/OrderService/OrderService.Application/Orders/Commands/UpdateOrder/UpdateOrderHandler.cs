using MediatR;
using OrderService.Application.Abstractions;
using OrderService.Application.Common;
using OrderService.Application.Contracts;
using OrderService.Domain.Entities;

namespace OrderService.Application.Orders.Commands.UpdateOrder;

public sealed class UpdateOrderHandler : IRequestHandler<UpdateOrderCommand, OrderDto?>
{
    private readonly IOrderRepository _orders;
    private readonly IInventoryClient _inventory;
    private readonly IStockReservationEnqueuer _enqueuer;

    public UpdateOrderHandler(IOrderRepository orders, IInventoryClient inventory, IStockReservationEnqueuer enqueuer)
    {
        _orders = orders;
        _inventory = inventory;
        _enqueuer = enqueuer;
    }

    public async Task<OrderDto?> Handle(UpdateOrderCommand cmd, CancellationToken ct)
    {
        //  Interface method is GetAsync
        var order = await _orders.GetAsync(cmd.OrderId, ct);
        if (order is null) return null;

        var role = (cmd.RequesterRole ?? "").Trim();
        var requesterCustomerId = (cmd.RequesterCustomerId ?? "").Trim();




        // Authorization: Admin can update any, Customer only own
        if (role == "Customer" &&
            !string.Equals(order.CustomerId, requesterCustomerId, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Cannot update another customer's order.");



        if (role != "Admin" && role != "Customer")
            throw new InvalidOperationException("Invalid role.");




        // Only pending orders can be updated
        if (order.Status != OrderStatus.Pending)
            throw new InvalidOperationException("Only Pending orders can be updated.");



        // Validate inventory for each requested item
        foreach (var item in cmd.Request.Items)
        {
            //  Interface method is GetProductAsync
            var product = await _inventory.GetProductAsync(item.ProductId, ct);
            if (product is null)
                throw new KeyNotFoundException($"Product not found: {item.ProductId}");

            if (product.Quantity < item.Quantity)
                throw new InvalidOperationException(
                    $"Insufficient stock for {item.ProductId}. Available={product.Quantity}, Requested={item.Quantity}");
        }



        // Replace items in domain
        var newItems = cmd.Request.Items.Select(i => new OrderItem(i.ProductId, i.Quantity));
        order.ReplaceItems(newItems);




        //  Persist
        await _orders.UpdateAsync(order, ct);
        await _orders.SaveChangesAsync(ct);



        //  Enqueue reservation work item (interface expects EnqueueAsync)
        var workItem = new StockReservationWorkItem(
            order.Id,
            cmd.Request.Items
                .Select(i => new StockReservationItem(i.ProductId, i.Quantity))
                .ToList()
        );

        await _enqueuer.EnqueueAsync(workItem, ct);

        return OrderDtoMapper.Map(order);
    }
}