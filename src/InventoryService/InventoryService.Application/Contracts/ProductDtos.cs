namespace InventoryService.Application.Contracts;

public  record ProductDto(
    Guid Id,
    string Name,
    string Category,
    decimal Price,
    int Quantity,
    long Version
);






public  record CreateProductRequest(string Name, string Category, decimal Price, int Quantity);





public  record UpdateProductRequest(string Name, string Category, decimal Price);


public  record AdjustQuantityRequest(int AdjustedStockQuantityChange);


