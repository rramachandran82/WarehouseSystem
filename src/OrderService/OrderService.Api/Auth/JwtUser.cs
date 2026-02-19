namespace OrderService.Api.Auth;

/// Minimal user shape required to issue JWTs (no password)
public  record JwtUser(string Username, string CustomerId, string Role);