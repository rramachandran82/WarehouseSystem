using FluentAssertions;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Commands;
using Xunit;

namespace OrderService.Tests;

public class CreateOrderValidatorTests
{
    [Fact]
    public void Validator_ShouldFail_WhenItemsEmpty()
    {
        var validator = new CreateOrderValidator();

        var cmd = new CreateOrderCommand(
            CustomerId: "cust1",
            Request: new CreateOrderRequest(new List<OrderItemRequest>())
        );

        var result = validator.Validate(cmd);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("at least one item"));
    }

    [Fact]
    public void Validator_ShouldFail_WhenQuantityIsZeroOrLess()
    {
        var validator = new CreateOrderValidator();

        var cmd = new CreateOrderCommand(
            CustomerId: "cust1",
            Request: new CreateOrderRequest(new List<OrderItemRequest>
            {
                new OrderItemRequest(Guid.NewGuid(), 0)
            })
        );

        var result = validator.Validate(cmd);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains("Quantity"));
    }

    [Fact]
    public void Validator_ShouldPass_ForValidRequest()
    {
        var validator = new CreateOrderValidator();

        var cmd = new CreateOrderCommand(
            CustomerId: "cust1",
            Request: new CreateOrderRequest(new List<OrderItemRequest>
            {
                new OrderItemRequest(Guid.NewGuid(), 1)
            })
        );

        var result = validator.Validate(cmd);

        result.IsValid.Should().BeTrue();
    }
}