using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OrderService.Api.Auth;
using OrderService.Application.Abstractions;
using OrderService.Application.Common;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Commands;
using OrderService.Application.Orders.Commands.UpdateOrder;
using OrderService.Application.Orders.Queries;

using OrderService.Domain.Entities;
using OrderService.Infrastructure.Async;
using OrderService.Infrastructure.Inventory;
using OrderService.Infrastructure.Persistence;
using OrderService.Infrastructure.Persistence.Auth;
using Serilog;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddEndpointsApiExplorer();

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

/*
  Swagger/OpenAPI with JWT Bearer security scheme
*/
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "OrderService", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

/*
  EF Core InMemory DBs
*/
builder.Services.AddDbContext<OrderDbContext>(opt => opt.UseInMemoryDatabase("OrderDb"));
builder.Services.AddDbContext<AuthDbContext>(opt => opt.UseInMemoryDatabase("AuthDb"));

/*
  Repositories
*/
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

/*
  MediatR + FluentValidation pipeline
*/
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<CreateOrderCommand>());
builder.Services.AddValidatorsFromAssemblyContaining<CreateOrderCommand>();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

/*
  Inventory client (InventoryService has NO auth as per requirement)
*/
builder.Services.AddHttpClient<IInventoryClient, InventoryHttpClient>((sp, http) =>
{
    var baseUrl = builder.Configuration["Inventory:BaseUrl"] ?? "http://localhost:5001";
    http.BaseAddress = new Uri(baseUrl);
    http.Timeout = TimeSpan.FromSeconds(5);
});

/*
  External JWT (client -> OrderService)
*/
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddSingleton<JwtTokenService>();

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = key
        };

        opt.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";

                await Results.Problem(
                    title: "Unauthorized",
                    detail: "Missing/invalid token. Please click Authorize and pass a valid Bearer token.",
                    statusCode: StatusCodes.Status401Unauthorized
                ).ExecuteAsync(context.HttpContext);
            },

            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/problem+json";

                await Results.Problem(
                    title: "Forbidden",
                    detail: "You are authenticated, but you don't have permission to access this endpoint.",
                    statusCode: StatusCodes.Status403Forbidden
                ).ExecuteAsync(context.HttpContext);
            }
        };
    });

/*
  Authorization policies
*/
builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});

/*
  Background stock deduction queue + worker (true async after order creation)
*/
builder.Services.AddSingleton<StockReservationQueue>();
builder.Services.AddSingleton<IStockReservationEnqueuer>(sp => sp.GetRequiredService<StockReservationQueue>());
builder.Services.AddHostedService<StockReservationWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();

/*
  Exception mapping:
  ValidationException -> 400
  KeyNotFoundException -> 404
  InvalidOperationException -> 409
  Others -> 500
*/
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async context =>
    {
        var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        var status =
            ex is ValidationException ? StatusCodes.Status400BadRequest :
            ex is KeyNotFoundException ? StatusCodes.Status404NotFound :
            ex is InvalidOperationException ? StatusCodes.Status409Conflict :
            StatusCodes.Status500InternalServerError;

        await Results.Problem(
            title: "Request failed",
            detail: ex?.Message,
            statusCode: status
        ).ExecuteAsync(context);
    });
});

app.UseAuthentication();
app.UseAuthorization();

app.UseStatusCodePages(async context =>
{
    var res = context.HttpContext.Response;

    if (res.StatusCode == StatusCodes.Status401Unauthorized ||
        res.StatusCode == StatusCodes.Status403Forbidden)
    {
        res.ContentType = "application/problem+json";
        await res.WriteAsJsonAsync(new
        {
            type = "about:blank",
            title = res.StatusCode == 401 ? "Unauthorized" : "Forbidden",
            status = res.StatusCode,
            detail = res.StatusCode == 401
                ? "Valid JWT is required."
                : "You do not have permission to access this resource."
        });
    }
});

/*
  Monitoring / liveness
*/
app.MapGet("/", () => Results.Ok("OrderService is running"));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

/*
  Seed (best-effort with retry):
  - Try to fetch real product ids from InventoryService (NO internal token)
  - Retry a few times to allow docker/local startup ordering
  - If still not ready -> log warning + skip seeding (DO NOT crash)
*/
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

    if (!await db.Orders.AnyAsync())
    {
        var rng = new Random(7);

        const int maxAttempts = 5;
        var delayBetweenAttempts = TimeSpan.FromSeconds(2);

        Guid[] productIds = Array.Empty<Guid>();

        var inventoryBaseUrl = builder.Configuration["Inventory:BaseUrl"] ?? "http://localhost:5001";

        using var http = new HttpClient
        {
            BaseAddress = new Uri(inventoryBaseUrl),
            Timeout = TimeSpan.FromSeconds(5)
        };

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var productsPage =
                    await http.GetFromJsonAsync<PagedResult<InventoryProductDto>>("/products?page=1&pageSize=50");

                productIds = productsPage?.Items.Select(p => p.Id).ToArray() ?? Array.Empty<Guid>();

                if (productIds.Length > 0)
                {
                    app.Logger.LogInformation(
                        "OrderService seed: loaded {Count} product ids from Inventory on attempt {Attempt}/{MaxAttempts}.",
                        productIds.Length, attempt, maxAttempts);
                    break;
                }

                app.Logger.LogWarning(
                    "OrderService seed: Inventory returned 0 products (attempt {Attempt}/{MaxAttempts}).",
                    attempt, maxAttempts);
            }
            catch (Exception ex)
            {
                app.Logger.LogWarning(
                    ex,
                    "OrderService seed: Inventory not reachable/not ready (attempt {Attempt}/{MaxAttempts}).",
                    attempt, maxAttempts);
            }

            if (attempt < maxAttempts)
                await Task.Delay(delayBetweenAttempts);
        }

        if (productIds.Length == 0)
        {
            app.Logger.LogWarning(
                "OrderService seed skipped: Inventory not ready after {MaxAttempts} attempts.",
                maxAttempts);
        }
        else
        {
            static void SetCreatedAt(Order o, DateTimeOffset at)
            {
                var prop = typeof(Order).GetProperty("CreatedAt",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                prop?.SetValue(o, at);
            }

            static void ForceStatus(Order o, OrderStatus status)
            {
                if (status == OrderStatus.Pending) return;

                if (status == OrderStatus.Processed)
                {
                    o.SetStatus(OrderStatus.Processed);
                    return;
                }

                if (status == OrderStatus.Shipped)
                {
                    o.SetStatus(OrderStatus.Processed);
                    o.SetStatus(OrderStatus.Shipped);
                    return;
                }

                if (status == OrderStatus.Canceled)
                {
                    o.SetStatus(OrderStatus.Canceled);
                    return;
                }
            }

            var customers = new[] { "cust1", "cust2" };

            for (var i = 1; i <= 300; i++)
            {
                var customerId = customers[rng.Next(customers.Length)];

                var itemCount = rng.Next(1, 5);
                var items = new List<OrderItem>(itemCount);

                for (var j = 0; j < itemCount; j++)
                {
                    var pid = productIds[rng.Next(productIds.Length)];
                    items.Add(new OrderItem(pid, rng.Next(1, 6)));
                }

                var order = new Order(Guid.NewGuid(), customerId, items);

                var daysBack = rng.Next(0, 121);
                var minutesBack = rng.Next(0, 24 * 60);
                SetCreatedAt(order, DateTimeOffset.UtcNow.AddDays(-daysBack).AddMinutes(-minutesBack));

                var statusRoll = rng.Next(0, 100);
                var status =
                    statusRoll < 45 ? OrderStatus.Pending :
                    statusRoll < 75 ? OrderStatus.Processed :
                    statusRoll < 90 ? OrderStatus.Shipped :
                    OrderStatus.Canceled;

                ForceStatus(order, status);

                db.Orders.Add(order);
            }

            await db.SaveChangesAsync();
        }
    }
}

/*
  Auth endpoints
*/
app.MapPost("/auth/register", async (AuthDbContext authDb, RegisterRequest req) =>
{
    var username = (req.Username ?? "").Trim();
    var password = req.Password ?? "";
    var role = (req.Role ?? "").Trim();

    if (string.IsNullOrWhiteSpace(username))
        return Results.BadRequest(new { error = "username_required" });

    if (string.IsNullOrWhiteSpace(password))
        return Results.BadRequest(new { error = "password_required" });

    role = role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" :
           role.Equals("Customer", StringComparison.OrdinalIgnoreCase) ? "Customer" : "";

    if (role == "")
        return Results.BadRequest(new { error = "invalid_role", allowed = new[] { "Admin", "Customer" } });

    var exists = await authDb.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower());
    if (exists) return Results.Conflict(new { error = "username_exists" });

    var customerId = string.IsNullOrWhiteSpace(req.CustomerId) ? username : req.CustomerId!.Trim();

    var entity = new UserAccount
    {
        Username = username,
        CustomerId = customerId,
        Role = role,
        PasswordHash = PasswordHashing.Hash(password)
    };

    authDb.Users.Add(entity);
    await authDb.SaveChangesAsync();

    return Results.Created($"/auth/users/{entity.Username}", new
    {
        entity.Username,
        entity.CustomerId,
        entity.Role
    });
})
.WithTags("Auth");

app.MapPost("/auth/token", async (AuthDbContext authDb, JwtTokenService tokens, LoginRequest req) =>
{
    var username = (req.Username ?? "").Trim();
    var password = req.Password ?? "";

    var entity = await authDb.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
    if (entity is null) return Results.Unauthorized();

    if (!PasswordHashing.Verify(password, entity.PasswordHash))
        return Results.Unauthorized();

    var jwtUser = new JwtUser(entity.Username, entity.CustomerId, entity.Role);
    return Results.Ok(new
    {
        access_token = tokens.CreateToken(jwtUser),
        role = entity.Role,
        customer_id = entity.CustomerId
    });
})
.WithTags("Auth");

/*
  Orders endpoints (all require authenticated user)
*/
var orders = app.MapGroup("/orders").WithTags("Orders").RequireAuthorization();

orders.MapPost("/", async (ClaimsPrincipal user, IMediator mediator, CreateOrderRequest req) =>
{
    var customerId = user.FindFirstValue("customer_id") ?? "";
    var role = user.FindFirstValue(ClaimTypes.Role) ?? "";
    if (role != "Customer") return Results.Forbid();

    var created = await mediator.Send(new CreateOrderCommand(customerId, req));
    return Results.Created($"/orders/{created.Id}", created);
});

orders.MapGet("/{id:guid}", async (ClaimsPrincipal user, IMediator mediator, Guid id) =>
{
    var dto = await mediator.Send(new GetOrderByIdQuery(id));
    if (dto is null) return Results.NotFound();

    var role = (user.FindFirstValue(ClaimTypes.Role) ?? "").Trim();
    var customerId = (user.FindFirstValue("customer_id") ?? "").Trim();

    if (role == "Admin") return Results.Ok(dto);
    if (role == "Customer" && string.Equals(dto.CustomerId, customerId, StringComparison.OrdinalIgnoreCase))
        return Results.Ok(dto);

    return Results.Forbid();
});

orders.MapGet("/", async (ClaimsPrincipal user, IMediator mediator,
    string? status,
    DateTimeOffset? from,
    DateTimeOffset? to,
    int page = 1,
    int pageSize = 20) =>
{
    OrderStatus? parsedStatus = null;

    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var s))
            return Results.BadRequest(new { error = "invalid_status", allowed = Enum.GetNames(typeof(OrderStatus)) });

        parsedStatus = s;
    }

    var role = user.FindFirstValue(ClaimTypes.Role) ?? "";
    var customerId = user.FindFirstValue("customer_id");
    var includeAll = role == "Admin";

    return Results.Ok(await mediator.Send(
        new SearchOrdersQuery(customerId, parsedStatus, from, to, page, pageSize, IncludeAllCustomers: includeAll)));
});

orders.MapPatch("/{id:guid}/status",
    [Authorize(Policy = "AdminOnly")] async (IMediator mediator, Guid id, UpdateOrderStatusRequest req) =>
    {
        var updated = await mediator.Send(new UpdateOrderStatusCommand(id, req.Status));
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    });

//  Update order (PUT /orders/{id}) 
// - Customer can update ONLY own order
// - Admin can update any order
// - Handler enforces: Pending-only + ownership + inventory validation + enqueue reservation
orders.MapPut("/{id:guid}", async (ClaimsPrincipal user, IMediator mediator, Guid id, UpdateOrderRequest req) =>
{
    var role = (user.FindFirstValue(ClaimTypes.Role) ?? "").Trim();
    var customerId = (user.FindFirstValue("customer_id") ?? "").Trim();

    var isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    var isCustomer = role.Equals("Customer", StringComparison.OrdinalIgnoreCase);

    if (!isAdmin && !isCustomer)
        return Results.Forbid();

    // Customer must have customer_id claim
    if (isCustomer && string.IsNullOrWhiteSpace(customerId))
        return Results.Unauthorized();

    //  Use your existing command signature
    var updated = await mediator.Send(new UpdateOrderCommand(
        OrderId: id,
        RequesterRole: role,
        RequesterCustomerId: string.IsNullOrWhiteSpace(customerId) ? null : customerId,
        Request: req
    ));

    // Handler returns null => not found
    return updated is null ? Results.NotFound() : Results.Ok(updated);
});

app.Run();

/*
  Existing API contracts
*/
public record RegisterRequest(string Username, string Password, string Role, string? CustomerId);
public record LoginRequest(string Username, string Password);



public partial class Program { }