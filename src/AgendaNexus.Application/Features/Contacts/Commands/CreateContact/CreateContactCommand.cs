using AgendaNexus.Application.DTOs;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.CreateContact;

public sealed record CreateContactCommand(
    string Name,
    string Email,
    string Phone,
    bool HasWhatsApp = false) : IRequest<ContactResponse>;
