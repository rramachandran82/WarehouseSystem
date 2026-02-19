using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Async;

public sealed class StockReservationWorker : BackgroundService
{
    private readonly StockReservationQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StockReservationWorker> _logger;

    public StockReservationWorker(
        StockReservationQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<StockReservationWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var workItem in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var inventory = scope.ServiceProvider.GetRequiredService<IInventoryClient>();
                var repo = scope.ServiceProvider.GetRequiredService<IOrderRepository>();

                // Deduct stock for all items (negative quantity change)


                var tasks = workItem.Items.Select(i =>
                    inventory.AdjustQuantityAsync(i.ProductId, AdjustedStockQuantityChange: -i.Quantity, stoppingToken));

                var results = await Task.WhenAll(tasks);



                // If any product not exist between validate and deduction, treat as failure


                if (results.Any(r => r is null))
                    throw new KeyNotFoundException("Stock deduction failed: one or more products not found during reserve.");

               
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Stock deduction failed for Order {OrderId}. Cancelling order.",
                    workItem.OrderId);



                // Cancel order when deduction fails


                using var scope = _scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IOrderRepository>();

                var order = await repo.GetAsync(workItem.OrderId, stoppingToken);


                if (order is not null)
                {
                    try
                    {
                        order.SetStatus(OrderStatus.Canceled);


                        await repo.UpdateAsync(order, stoppingToken);
                        await repo.SaveChangesAsync(stoppingToken);
                    }
                    catch (Exception cancelEx)
                    {
                        _logger.LogError(cancelEx,
                            "Failed to cancel Order {OrderId} after stock deduction failure.",
                            workItem.OrderId);
                    }
                }
            }
        }
    }
}