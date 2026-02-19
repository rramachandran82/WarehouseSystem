using Microsoft.OpenApi.Models;
using Serilog;



// Reads routes loaded earlier

//Intercepts matching paths

//Forwards request to target service



var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc
  .ReadFrom.Configuration(ctx.Configuration)
  .Enrich.FromLogContext()
  .WriteTo.Console()
  .WriteTo.File("Logs/gateway-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
  .AddReverseProxy()
  .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "API Gateway");
});

app.MapGet("/", () => Results.Ok(new
{
    service = "ApiGateway",
    routes = new[]
    {
        "/order/{**catch-all} -> OrderService",
        "/inventory/{**catch-all} -> InventoryService"
    },
    examples = new[]
    {
        "GET /order/swagger",
        "GET /inventory/swagger"
    }
}));

app.MapReverseProxy();

app.Run();

public partial class Program { }
