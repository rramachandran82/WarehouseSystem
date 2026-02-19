using FluentAssertions;
using Moq;
using OrderService.Application.Abstractions;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Commands;
using OrderService.Domain.Entities;
using Xunit;

namespace OrderService.Tests;

public class OrderCreationValidationTests
{
    [Fact]
    public async Task CreateOrder_ShouldRejectIfProductDoesNotExist()
    {
        var repo = new Mock<IOrderRepository>();
        repo.Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        repo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        var inventory = new Mock<IInventoryClient>();
        inventory.Setup(i => i.GetProductAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((InventoryProductDto?)null);

        var stockEnqueuer = new Mock<IStockReservationEnqueuer>();



        stockEnqueuer
            .Setup(x => x.EnqueueAsync(It.IsAny<StockReservationWorkItem>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var handler = new CreateOrderHandler(repo.Object, inventory.Object, stockEnqueuer.Object);

        var req = new CreateOrderRequest(new List<OrderItemRequest> { new(Guid.NewGuid(), 1) });

        Func<Task> act = () => handler.Handle(new CreateOrderCommand("cust1", req), default);

        await act.Should()
            .ThrowAsync<KeyNotFoundException>()
            .WithMessage("*does not exist*");
    }

    [Fact]
    public async Task CreateOrder_ShouldRejectIfInsufficientAvailableStock()
    {
        var repo = new Mock<IOrderRepository>();
        repo.Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        repo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);



        var pid = Guid.NewGuid();

        var inventory = new Mock<IInventoryClient>();
        inventory.Setup(i => i.GetProductAsync(pid, It.IsAny<CancellationToken>()))
            // InventoryProductDto(Guid Id, string Name, string Category, decimal Price, int Quantity, long Version)
            .ReturnsAsync(new InventoryProductDto(pid, "A", "Cat", 10m, 2, 0));





        var stockEnqueuer = new Mock<IStockReservationEnqueuer>();

        stockEnqueuer
            .Setup(x => x.EnqueueAsync(It.IsAny<StockReservationWorkItem>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var handler = new CreateOrderHandler(repo.Object, inventory.Object, stockEnqueuer.Object);

        var req = new CreateOrderRequest(new List<OrderItemRequest> { new(pid, 5) });

        Func<Task> act = () => handler.Handle(new CreateOrderCommand("cust1", req), default);

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient stock*");
    }
}