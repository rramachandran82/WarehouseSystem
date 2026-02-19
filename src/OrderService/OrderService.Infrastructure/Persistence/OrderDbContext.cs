using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Common;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Persistence;

public  class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Domain events are part of the DDD model and must never be mapped by EF Core
        modelBuilder.Ignore<DomainEvent>();

        modelBuilder.Entity<Order>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.CustomerId).HasMaxLength(80).IsRequired();
            b.Property(x => x.Status).HasConversion<int>();
            b.Property(x => x.Version).IsRequired();

            b.Ignore(x => x.DomainEvents);

            // Map Items (public navigation) and tell EF to use the private backing field "_items"

            /*    b.HasMany(o => o.Items)
                    .WithOne()
                    .HasForeignKey("OrderId")                 
                    .OnDelete(DeleteBehavior.Cascade);

                b.Navigation(o => o.Items)
                    .HasField("_items")*/
            b.HasMany(o => o.Items)
             .WithOne()
             .OnDelete(DeleteBehavior.Cascade);

            b.Navigation(o => o.Items).HasField("_items")

                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<OrderItem>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.ProductId).IsRequired();
            b.Property(x => x.Quantity).IsRequired();
        });
    }
}
