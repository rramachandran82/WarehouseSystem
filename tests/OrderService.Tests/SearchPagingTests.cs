using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Orders.Queries;
using OrderService.Infrastructure.Persistence;
using OrderService.Domain.Entities;
using Xunit;

namespace OrderService.Tests;

public class SearchPagingTests
{
    [Fact]
    public async Task SearchOrders_ShouldRespectCustomerScope_WhenIncludeAllCustomersFalse()
    {
        var opts = new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        await using var db = new OrderDbContext(opts);
        db.Orders.Add(new Order(Guid.NewGuid(), "cust1", new[] { new OrderItem(Guid.NewGuid(), 1) }));
        db.Orders.Add(new Order(Guid.NewGuid(), "cust2", new[] { new OrderItem(Guid.NewGuid(), 1) }));
        await db.SaveChangesAsync();


        var repo = new OrderRepository(db);
        var handler = new SearchOrdersHandler(repo);



        var res = await handler.Handle(new SearchOrdersQuery("cust1", null, null, null, 1, 10, IncludeAllCustomers: false), default);

        res.TotalCount.Should().Be(1);
        res.Items.Single().CustomerId.Should().Be("cust1");
    }
}
