namespace AgendaNexus.Application.DTOs;

public sealed record UpdateContactRequest(
    string Name,
    string Email,
    string Phone,
    bool? IsActive = null,
    bool? HasWhatsApp = null);
