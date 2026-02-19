using System.ComponentModel.DataAnnotations;

namespace OrderService.Infrastructure.Persistence.Auth;

public  class UserAccount
{
    [Key]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [MaxLength(300)]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Role { get; set; } = "Customer"; // Admin | Customer

    [MaxLength(100)]
    public string CustomerId { get; set; } = string.Empty;
}