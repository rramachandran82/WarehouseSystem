using System.Reflection;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Orders.Queries;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Persistence;
using Xunit;

namespace OrderService.Tests;

public class SearchOrdersHandlerTests
{
    [Fact]
    public async Task SearchOrders_ShouldRespectCustomerScope_WhenIncludeAllCustomersFalse()
    {
        var (db, handler) = await BuildDbAndHandlerAsync();

        db.Orders.Add(NewOrder("cust1", createdAtUtc: DateTimeOffset.UtcNow.AddDays(-1), status: OrderStatus.Pending));
        db.Orders.Add(NewOrder("cust2", createdAtUtc: DateTimeOffset.UtcNow.AddDays(-1), status: OrderStatus.Pending));
        await db.SaveChangesAsync();




        var res = await handler.Handle(
            new SearchOrdersQuery("cust1", null, null, null, Page: 1, PageSize: 10, IncludeAllCustomers: false),
            default);

        res.TotalCount.Should().Be(1);
        res.Items.Should().HaveCount(1);
        res.Items.Single().CustomerId.Should().Be("cust1");
    }

    [Fact]
    public async Task SearchOrders_ShouldReturnAll_WhenIncludeAllCustomersTrue_AdminPath()
    {
        var (db, handler) = await BuildDbAndHandlerAsync();

        db.Orders.Add(NewOrder("cust1", DateTimeOffset.UtcNow.AddDays(-1), OrderStatus.Pending));
        db.Orders.Add(NewOrder("cust2", DateTimeOffset.UtcNow.AddDays(-1), OrderStatus.Pending));
        await db.SaveChangesAsync();

        var res = await handler.Handle(
            new SearchOrdersQuery(CustomerId: null, Status: null, From: null, To: null, Page: 1, PageSize: 10, IncludeAllCustomers: true),
            default);

        res.TotalCount.Should().Be(2);
        res.Items.Should().HaveCount(2);
        res.Items.Select(x => x.CustomerId).Should().BeEquivalentTo(new[] { "cust1", "cust2" });


    }

    [Fact]
    public async Task SearchOrders_ShouldFilterByStatus()
    {
        var (db, handler) = await BuildDbAndHandlerAsync();

        db.Orders.Add(NewOrder("cust1", DateTimeOffset.UtcNow.AddDays(-1), OrderStatus.Pending));
        db.Orders.Add(NewOrder("cust1", DateTimeOffset.UtcNow.AddDays(-2), OrderStatus.Processed));
        db.Orders.Add(NewOrder("cust1", DateTimeOffset.UtcNow.AddDays(-3), OrderStatus.Processed));
        await db.SaveChangesAsync();

        var res = await handler.Handle(
            new SearchOrdersQuery("cust1", Status: OrderStatus.Processed, From: null, To: null, Page: 1, PageSize: 10, IncludeAllCustomers: false),
            default);

        res.TotalCount.Should().Be(2);
        res.Items.Should().OnlyContain(x => x.Status == OrderStatus.Processed);
    }

    [Fact]
    public async Task SearchOrders_ShouldFilterByDateRange_FromTo_Inclusive()
    {
        var (db, handler) = await BuildDbAndHandlerAsync();

        var t1 = DateTimeOffset.UtcNow.AddDays(-10);
        var t2 = DateTimeOffset.UtcNow.AddDays(-5);
        var t3 = DateTimeOffset.UtcNow.AddDays(-1);

        db.Orders.Add(NewOrder("cust1", t1, OrderStatus.Pending));     // OUT (before range)
        db.Orders.Add(NewOrder("cust1", t2, OrderStatus.Pending));     // IN
        db.Orders.Add(NewOrder("cust1", t3, OrderStatus.Pending));     // OUT (after range)
        await db.SaveChangesAsync();

        var from = DateTimeOffset.UtcNow.AddDays(-6);
        var to = DateTimeOffset.UtcNow.AddDays(-2);



        var res = await handler.Handle(
            new SearchOrdersQuery("cust1", Status: null, From: from, To: to, Page: 1, PageSize: 10, IncludeAllCustomers: false),
            default);
        res.TotalCount.Should().Be(1);
        res.Items.Single().CreatedAt.Should().BeCloseTo(t2, precision: TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task SearchOrders_ShouldRespectPagination_Page2_PageSize1()
    {
        var (db, handler) = await BuildDbAndHandlerAsync();

        // CreatedAt desc ordering in handler
        var newest = DateTimeOffset.UtcNow.AddDays(-1);
        var middle = DateTimeOffset.UtcNow.AddDays(-2);
        var oldest = DateTimeOffset.UtcNow.AddDays(-3);

        db.Orders.Add(NewOrder("cust1", oldest, OrderStatus.Pending));

        db.Orders.Add(NewOrder("cust1", middle, OrderStatus.Pending));

        db.Orders.Add(NewOrder("cust1", newest, OrderStatus.Pending));
        await db.SaveChangesAsync();

        var page1 = await handler.Handle(
            new SearchOrdersQuery("cust1", null, null, null, Page: 1, PageSize: 1, IncludeAllCustomers: false),
            default);

        var page2 = await handler.Handle(
            new SearchOrdersQuery("cust1", null, null, null, Page: 2, PageSize: 1, IncludeAllCustomers: false),
            default);



        page1.TotalCount.Should().Be(3);
        page2.TotalCount.Should().Be(3);
        page1.Items.Should().HaveCount(1);
        page2.Items.Should().HaveCount(1);
        page1.Items.Single().CreatedAt.Should().BeCloseTo(newest, TimeSpan.FromSeconds(1));
        page2.Items.Single().CreatedAt.Should().BeCloseTo(middle, TimeSpan.FromSeconds(1));
    }

    private static async Task<(OrderDbContext db, SearchOrdersHandler handler)> BuildDbAndHandlerAsync()
    {
        var opts = new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new OrderDbContext(opts);
        await db.Database.EnsureCreatedAsync();
        var repo = new OrderRepository(db);
        var handler = new SearchOrdersHandler(repo);

        return (db, handler);
    }

    private static Order NewOrder(string customerId, DateTimeOffset createdAtUtc, OrderStatus status)
    {
        var order = new Order(Guid.NewGuid(), customerId, new[] { new OrderItem(Guid.NewGuid(), 1) });

        // Set status if needed (Pending -> Processed is allowed)
        if (status != OrderStatus.Pending)
            order.SetStatus(status);

        // Order.CreatedAt has private setter; set via reflection for deterministic tests
        typeof(Order)
            .GetProperty(nameof(Order.CreatedAt), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(order, createdAtUtc);



        return order;
    }
}