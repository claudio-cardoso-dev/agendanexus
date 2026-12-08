namespace AgendaNexus.Application.DTOs;

public sealed record ContactResponse(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool IsActive,
    bool HasWhatsApp);
