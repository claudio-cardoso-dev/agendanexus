using AgendaNexus.Application.DTOs;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.UpdateContact;

public sealed record UpdateContactCommand(
    Guid UserId,
    Guid Id,
    string Name,
    string Email,
    string Phone,
    bool? IsActive = null,
    bool? HasWhatsApp = null) : IRequest<ContactResponse>;
