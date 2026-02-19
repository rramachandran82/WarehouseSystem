using FluentAssertions;
using InventoryService.Domain.Entities;
using Xunit;

namespace InventoryService.Tests;

public class ProductStockTests
{
    [Fact]
    public void Reserve_ShouldNotAllowMoreThanInStock()
    {
        var p = new Product("Pen", "Stationery", 10m, 5);
        Action act = () => p.Reserve(10);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient*");
    }




    [Fact]
    public void Reserve_ShouldDecrementQuantity()
    {
        var p = new Product("Pen", "Stationery", 10m, 5);

        p.Reserve(3);
        p.Quantity.Should().Be(2);

        p.AdjustQuantity(4);


        p.Quantity.Should().Be(6);
    }




    [Fact]
    public void AdjustQuantity_ShouldNotAllowBelowZero()
    {
        var p = new Product("Pen", "Stationery", 10m, 5);

        Action act = () => p.AdjustQuantity(-6);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*below zero*");
    }
}
