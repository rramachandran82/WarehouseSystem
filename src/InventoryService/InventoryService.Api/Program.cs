

using FluentValidation;
using InventoryService.Application.Abstractions;
using InventoryService.Application.Common;
using InventoryService.Application.Products.Commands;
using InventoryService.Application.Products.Queries;
using InventoryService.Domain.Entities;               //  ADDED (for Product entity)
using InventoryService.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog (reads Serilog section from appsettings.json)
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "InventoryService.Api", Version = "v1" });
});

// Persistence (InMemory)
builder.Services.AddDbContext<InventoryDbContext>(opt => opt.UseInMemoryDatabase("InventoryDb"));

// Repository
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// MediatR + FluentValidation pipeline behavior
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<CreateProductCommand>());
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductCommand>();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); // /swagger
}

app.UseSerilogRequestLogging();

// Centralized exception handling -> ProblemDetails
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async context =>
    {
        var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        var status =
            ex is ValidationException ? StatusCodes.Status400BadRequest :
            ex is InvalidOperationException ? StatusCodes.Status409Conflict :
            StatusCodes.Status500InternalServerError;

        await Results.Problem(
            title: "Request failed",
            detail: ex?.Message,
            statusCode: status
        ).ExecuteAsync(context);
    });
});

// Basic endpoints
app.MapGet("/", () => Results.Ok("InventoryService is running"));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

//  SEED DATA 
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

   
    await db.Database.EnsureCreatedAsync();

    // Seed only if empty
    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            // Electronics
            new Product( "Laptop", "Electronics", 80000m, 25),
            new Product( "Mouse", "Electronics", 800m, 100),
            new Product( "Keyboard", "Electronics", 1500m, 80),
            new Product( "Monitor", "Electronics", 12000m, 35),
            new Product( "Headphones", "Electronics", 2500m, 60),

            // Furniture
            new Product("Desk Chair", "Furniture", 5500m, 15),
            new Product( "Office Desk", "Furniture", 9500m, 12),

            // Stationery
            new Product( "Notebook", "Stationery", 60m, 200),
            new Product( "Pen", "Stationery", 20m, 500)
        );

        await db.SaveChangesAsync();
    }
}
//  END SEED 


// -------------------- Products (NO AUTH REQUIRED) --------------------
var products = app.MapGroup("/products").WithTags("Products");

products.MapGet("/", async (IMediator mediator, string? category, int page = 1, int pageSize = 20) =>
    Results.Ok(await mediator.Send(new SearchProductsQuery(category, null, null, page, pageSize))));

products.MapGet("/search", async (IMediator mediator, string? category, decimal? minPrice, decimal? maxPrice, int page = 1, int pageSize = 20) =>
    Results.Ok(await mediator.Send(new SearchProductsQuery(category, minPrice, maxPrice, page, pageSize))));

products.MapGet("/low-stock", async (IMediator mediator, int threshold = 10) =>
    Results.Ok(await mediator.Send(new GetLowStockProductsQuery(threshold))));

products.MapGet("/{id:guid}", async (IMediator mediator, Guid id) =>
{
    var p = await mediator.Send(new GetProductByIdQuery(id));
    return p is not null ? Results.Ok(p) : Results.NotFound();
});

products.MapPost("/", async (IMediator mediator, InventoryService.Application.Contracts.CreateProductRequest req) =>
{
    var created = await mediator.Send(new CreateProductCommand(req));
    return Results.Created($"/products/{created.Id}", created);
});

products.MapPut("/{id:guid}", async (IMediator mediator, Guid id, InventoryService.Application.Contracts.UpdateProductRequest req) =>
    (await mediator.Send(new UpdateProductCommand(id, req))) is { } updated ? Results.Ok(updated) : Results.NotFound());

products.MapDelete("/{id:guid}", async (IMediator mediator, Guid id) =>
    (await mediator.Send(new InventoryService.Application.Products.Commands.DeleteProductCommand(id)))
        ? Results.NoContent()
        : Results.NotFound());

products.MapPost("/{id:guid}/adjust-quantity",
    async (IMediator mediator, Guid id, InventoryService.Application.Contracts.AdjustQuantityRequest req) =>
        (await mediator.Send(new AdjustQuantityCommand(id, req.AdjustedStockQuantityChange))) is { } updated
            ? Results.Ok(updated)
            : Results.NotFound());

app.Run();

public partial class Program { }