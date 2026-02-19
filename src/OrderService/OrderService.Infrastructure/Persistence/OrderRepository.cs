using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Persistence;

public  class OrderRepository(OrderDbContext db) : IOrderRepository
{
    public async Task<Order?> GetAsync(Guid id, CancellationToken ct)
        => await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(x => x.Id == id, ct);

    public IQueryable<Order> Query() => db.Orders.Include(o => o.Items);

    public async Task AddAsync(Order order, CancellationToken ct)
        => await db.Orders.AddAsync(order, ct);

    public Task UpdateAsync(Order order, CancellationToken ct)
    {
        db.Orders.Update(order);

        return Task.CompletedTask;



    }

    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}