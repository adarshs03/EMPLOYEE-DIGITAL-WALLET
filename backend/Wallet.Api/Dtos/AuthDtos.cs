namespace Wallet.Api.Dtos;

public record LoginRequest(string Username, string Password);
public record LoginResponse(string Token, string Role, string Name, int? UserId);
