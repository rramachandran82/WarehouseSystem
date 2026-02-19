

namespace OrderService.Application.Abstractions;

public  record InventoryProductDto(Guid Id, string Name, string Category, decimal Price, int Quantity, long Version);
//Abstraction over Inventory API calls:  GetProductAsync(productId)  AdjustQuantityAsync(productId, change)

public interface IInventoryClient
{
    Task<InventoryProductDto?> GetProductAsync(Guid productId, CancellationToken ct);

    /// <summary>
    /// Decrements stock for the given product (simple synchronous call).
    /// Throws if insufficient stock.
    /// </summary>
    //Task<InventoryProductDto?> ReserveStockAsync(Guid productId, int quantity, CancellationToken ct);
    /// <summary>
    /// Adjusts stock by AdjustedStockQuantityChange. Use negative AdjustedStockQuantityChange to deduct stock.
    /// Throws if insufficient stock (409 from InventoryService).
    /// </summary>
    Task<InventoryProductDto?> AdjustQuantityAsync(Guid productId, int AdjustedStockQuantityChange, CancellationToken ct);
}
