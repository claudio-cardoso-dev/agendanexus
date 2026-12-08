namespace AgendaNexus.Application.DTOs;

public sealed record RegisterRequest(string Name, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record UserProfileResponse(Guid Id, string Name, string Email, string Role);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserProfileResponse User);
