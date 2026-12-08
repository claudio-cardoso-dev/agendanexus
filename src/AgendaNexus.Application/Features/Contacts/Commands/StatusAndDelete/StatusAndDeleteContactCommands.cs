using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.StatusAndDelete;

public sealed record ActivateContactCommand(Guid UserId, Guid Id) : IRequest;
public sealed record DeactivateContactCommand(Guid UserId, Guid Id) : IRequest;
public sealed record DeleteContactCommand(Guid UserId, Guid Id) : IRequest;

public sealed class ActivateContactCommandHandler : IRequestHandler<ActivateContactCommand>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;

    public ActivateContactCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task Handle(ActivateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.UserId, request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        contact.Activate();
        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new ContactIntegrationEvent(
                Guid.NewGuid(), request.UserId, contact.Id, "ContactActivated",
                contact.Name, contact.Email, contact.Phone, DateTime.UtcNow),
            cancellationToken);
    }
}

public sealed class DeactivateContactCommandHandler : IRequestHandler<DeactivateContactCommand>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;

    public DeactivateContactCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task Handle(DeactivateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.UserId, request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        contact.Deactivate();
        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new ContactIntegrationEvent(
                Guid.NewGuid(), request.UserId, contact.Id, "ContactDeactivated",
                contact.Name, contact.Email, contact.Phone, DateTime.UtcNow),
            cancellationToken);
    }
}

public sealed class DeleteContactCommandHandler : IRequestHandler<DeleteContactCommand>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;

    public DeleteContactCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task Handle(DeleteContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.UserId, request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        _writeRepository.Delete(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new ContactIntegrationEvent(
                Guid.NewGuid(), request.UserId, contact.Id, "ContactDeleted",
                contact.Name, contact.Email, contact.Phone, DateTime.UtcNow),
            cancellationToken);
    }
}
