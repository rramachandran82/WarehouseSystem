using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Contracts;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Persistence;
using OrderService.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;


namespace OrderService.Tests;

public sealed class AuthorizationIntegrationTests : IClassFixture<TestOrderServiceFactory>
{
    private readonly TestOrderServiceFactory _factory;

    public AuthorizationIntegrationTests(TestOrderServiceFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Customer_CannotRead_OtherCustomersOrder()
    {
        // Arrange: seed order for cust2
        var orderId = await SeedOrderAsync(customerId: "cust2", status: OrderStatus.Pending);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateToken(role: "Customer", customerId: "cust1"));

        // Act
        var resp = await client.GetAsync($"/orders/{orderId}");

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }


    [Fact]
    public async Task Customer_CanRead_OwnOrder()
    {
        var orderId = await SeedOrderAsync(customerId: "cust1", status: OrderStatus.Pending);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateToken(role: "Customer", customerId: "cust1"));

        var resp = await client.GetAsync($"/orders/{orderId}");




        resp.StatusCode.Should().Be(HttpStatusCode.OK);



        var dto = await resp.Content.ReadFromJsonAsync<OrderDto>(
        new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        });
        dto.Should().NotBeNull();
        dto!.Id.Should().Be(orderId);
        dto.CustomerId.Should().Be("cust1");
    }

    [Fact]
    public async Task Admin_CanRead_AnyOrder()
    {
        var orderId = await SeedOrderAsync(customerId: "cust2", status: OrderStatus.Pending);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateToken(role: "Admin"));




        var resp = await client.GetAsync($"/orders/{orderId}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Customer_CannotPatch_Status()
    {
        var orderId = await SeedOrderAsync(customerId: "cust1", status: OrderStatus.Pending);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateToken(role: "Customer", customerId: "cust1"));
        var resp = await client.PatchAsJsonAsync($"/orders/{orderId}/status", new { status = "Processed" });



        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_CanPatch_Status()
    {
        var orderId = await SeedOrderAsync(customerId: "cust1", status: OrderStatus.Pending);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateToken(role: "Admin"));



        var resp = await client.PatchAsJsonAsync($"/orders/{orderId}/status", new { status = "Processed" });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify persisted
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var saved = await db.Orders.FindAsync(orderId);
        saved.Should().NotBeNull();
        saved!.Status.Should().Be(OrderStatus.Processed);
    }

    private async Task<Guid> SeedOrderAsync(string customerId, OrderStatus status)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = new Order(Guid.NewGuid(), customerId, new[] { new OrderItem(Guid.NewGuid(), 1) });

        // Make status check  (Pending -> Processed allowed)
        if (status != OrderStatus.Pending)
            order.SetStatus(status);



        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return order.Id;
    }
}