namespace AgendaNexus.Application.DTOs;

public sealed record CreateContactRequest(
    string Name,
    string Email,
    string Phone,
    bool HasWhatsApp = false);
