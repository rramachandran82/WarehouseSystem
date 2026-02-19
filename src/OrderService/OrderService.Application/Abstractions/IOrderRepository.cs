using OrderService.Domain.Entities;

namespace OrderService.Application.Abstractions;
//Keeps Application layer independent of EF Core.
public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken ct);
    IQueryable<Order> Query();


    Task AddAsync(Order order, CancellationToken ct);
    Task UpdateAsync(Order order, CancellationToken ct);



    Task<int> SaveChangesAsync(CancellationToken ct);
}
