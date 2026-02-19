using FluentAssertions;
using InventoryService.Application.Products.Queries;
using InventoryService.Infrastructure.Persistence;
using InventoryService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryService.Tests;

public class ProductSearchPagingTests
{
    [Fact]
    public async Task SearchProducts_ShouldFilterSortAndPaginate()
    {
        var opts = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        await using var db = new InventoryDbContext(opts);
        db.Products.AddRange(
            new Product("B", "Cat1", 100, 5),
            new Product("A", "Cat1", 50, 20),
            new Product("C", "Cat2", 70, 9)
        );
        await db.SaveChangesAsync();

        var repo = new ProductRepository(db);
        var handler = new SearchProductsHandler(repo);

        var res = await handler.Handle(new SearchProductsQuery("Cat1", 0, 1000, 1, 10), default);

        res.TotalCount.Should().Be(2);
        res.Items.Select(x => x.Name).Should().ContainInOrder("A", "B");
    }




    [Fact]
    public async Task LowStock_ShouldReturnBelowThreshold_ByAvailable()
    {
        var opts = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        await using var db = new InventoryDbContext(opts);
        var a = new Product("A", "Cat1", 10, 9);
        var b = new Product("B", "Cat1", 10, 10);
        var c = new Product("C", "Cat1", 10, 1);
        b.Reserve(5);

        db.Products.AddRange(a, b, c);
        await db.SaveChangesAsync();




        var repo = new ProductRepository(db);
        var handler = new GetLowStockProductsHandler(repo);

        var res = await handler.Handle(new GetLowStockProductsQuery(10), default);
        res.Select(x => x.Name).Should().BeEquivalentTo(new[] { "C", "B", "A" }, opt => opt.WithStrictOrdering());
    }
}
