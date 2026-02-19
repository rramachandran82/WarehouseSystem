using Microsoft.EntityFrameworkCore;

namespace OrderService.Infrastructure.Persistence.Auth;

public  class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> Users => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserAccount>(b =>
        {
            b.HasKey(x => x.Username);
            b.Property(x => x.Username).IsRequired().HasMaxLength(100);
            b.Property(x => x.PasswordHash).IsRequired().HasMaxLength(300);
            b.Property(x => x.Role).IsRequired().HasMaxLength(50);
            b.Property(x => x.CustomerId).IsRequired().HasMaxLength(100);
        });
    }
}