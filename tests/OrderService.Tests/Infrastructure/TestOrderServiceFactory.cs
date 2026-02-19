using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Infrastructure.Persistence;

namespace OrderService.Tests.Infrastructure;

public sealed class TestOrderServiceFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"OrderDb_{Guid.NewGuid()}";

    public const string TestIssuer = "OrderService";
    public const string TestAudience = "WarehouseClients";
    public const string TestSigningKey = "ABCDEFGHIJKLMNOPQRSTUVWXYZ012345";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        static string FindApiProjectDir()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "src", "OrderService", "OrderService.Api");
                if (Directory.Exists(candidate))
                    return candidate;

                dir = dir.Parent;
            }




            throw new DirectoryNotFoundException(
                "Could not locate src/OrderService/OrderService.Api from AppContext.BaseDirectory. " +
                "Ensure tests are run from within the repository structure."
            );
        }

        var projectDir = FindApiProjectDir();
        builder.UseContentRoot(projectDir);

        builder.ConfigureAppConfiguration((context, config) =>
        {
            var overrides = new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Inventory:BaseUrl"] = "http://localhost:59999"
            };

            config.AddInMemoryCollection(overrides);
        });

        builder.ConfigureServices(services =>
        {
            var dbCtx = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<OrderDbContext>)
            );




            if (dbCtx != null)
                services.Remove(dbCtx);

            services.AddDbContext<OrderDbContext>(opt => opt.UseInMemoryDatabase(_dbName));
        });
    }
}