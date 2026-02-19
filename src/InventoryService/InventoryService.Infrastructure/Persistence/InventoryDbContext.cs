using InventoryService.Domain.Common;
using InventoryService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Infrastructure.Persistence;

public  class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Domain events are part of the DDD model and must never be mapped by EF Core
        modelBuilder.Ignore<DomainEvent>();




        modelBuilder.Entity<Product>(b =>
        {
            b.HasKey(x => x.Id);
            b.Ignore(x => x.DomainEvents);
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Category).HasMaxLength(60).IsRequired();
            b.Property(x => x.Price).HasPrecision(18, 2);
            b.Property(x => x.Quantity).IsRequired();
            b.Property(x => x.Version).IsRequired();
        });
    }
}
