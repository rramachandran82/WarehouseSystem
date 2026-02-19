using InventoryService.Application.Abstractions;
using InventoryService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Infrastructure.Persistence;

public  class ProductRepository(InventoryDbContext db) : IProductRepository
{
    public async Task<Product?> GetAsync(Guid id, CancellationToken ct)
        => await db.Products.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(Product product, CancellationToken ct)
        => await db.Products.AddAsync(product, ct);




    public Task UpdateAsync(Product product, CancellationToken ct)
    {
        db.Products.Update(product);

        return Task.CompletedTask;
    }

    public Task DeleteAsync(Product product, CancellationToken ct)
    {
        db.Products.Remove(product);



        return Task.CompletedTask;

    }

    public IQueryable<Product> Query() => db.Products;

  

    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
