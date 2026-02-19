using InventoryService.Domain.Entities;

namespace InventoryService.Application.Abstractions;

public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id, CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);



    Task UpdateAsync(Product product, CancellationToken ct);
    Task DeleteAsync(Product product, CancellationToken ct);

    IQueryable<Product> Query();

 

    Task<int> SaveChangesAsync(CancellationToken ct);
}
