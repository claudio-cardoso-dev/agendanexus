using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.StatusAndDelete;

public sealed record ActivateContactCommand(Guid Id) : IRequest;
public sealed record DeactivateContactCommand(Guid Id) : IRequest;
public sealed record DeleteContactCommand(Guid Id) : IRequest;

public sealed class ActivateContactCommandHandler : IRequestHandler<ActivateContactCommand>
{
    private readonly IContactWriteRepository _writeRepository;

    public ActivateContactCommandHandler(IContactWriteRepository writeRepository)
    {
        _writeRepository = writeRepository;
    }

    public async Task Handle(ActivateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        contact.Activate();
        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DeactivateContactCommandHandler : IRequestHandler<DeactivateContactCommand>
{
    private readonly IContactWriteRepository _writeRepository;

    public DeactivateContactCommandHandler(IContactWriteRepository writeRepository)
    {
        _writeRepository = writeRepository;
    }

    public async Task Handle(DeactivateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        contact.Deactivate();
        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DeleteContactCommandHandler : IRequestHandler<DeleteContactCommand>
{
    private readonly IContactWriteRepository _writeRepository;

    public DeleteContactCommandHandler(IContactWriteRepository writeRepository)
    {
        _writeRepository = writeRepository;
    }

    public async Task Handle(DeleteContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        _writeRepository.Delete(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);
    }
}
