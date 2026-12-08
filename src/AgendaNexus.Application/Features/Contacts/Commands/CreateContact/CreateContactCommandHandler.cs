using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.CreateContact;

public sealed class CreateContactCommandHandler : IRequestHandler<CreateContactCommand, ContactResponse>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;
    private readonly IMapper _mapper;

    public CreateContactCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher,
        IMapper mapper)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
        _mapper = mapper;
    }

    public async Task<ContactResponse> Handle(CreateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = new Contact(request.UserId, request.Name, request.Email, request.Phone, request.HasWhatsApp);

        await _writeRepository.AddAsync(contact, cancellationToken);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new ContactIntegrationEvent(
                Guid.NewGuid(),
                request.UserId,
                contact.Id,
                "ContactCreated",
                contact.Name,
                contact.Email,
                contact.Phone,
                DateTime.UtcNow),
            cancellationToken);

        return _mapper.Map<ContactResponse>(contact);
    }
}
