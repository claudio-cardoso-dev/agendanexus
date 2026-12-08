using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.UpdateContact;

public sealed class UpdateContactCommandHandler : IRequestHandler<UpdateContactCommand, ContactResponse>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;
    private readonly IMapper _mapper;

    public UpdateContactCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher,
        IMapper mapper)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
        _mapper = mapper;
    }

    public async Task<ContactResponse> Handle(UpdateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.UserId, request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        contact.Update(request.Name, request.Email, request.Phone, request.IsActive, request.HasWhatsApp);

        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new ContactIntegrationEvent(
                Guid.NewGuid(),
                request.UserId,
                contact.Id,
                "ContactUpdated",
                contact.Name,
                contact.Email,
                contact.Phone,
                DateTime.UtcNow),
            cancellationToken);

        return _mapper.Map<ContactResponse>(contact);
    }
}
