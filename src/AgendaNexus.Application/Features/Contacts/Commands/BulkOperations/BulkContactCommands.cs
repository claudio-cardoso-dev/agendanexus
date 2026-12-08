using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.BulkOperations;

public sealed record BulkActivateContactsCommand(Guid UserId, IReadOnlyCollection<Guid> Ids) : IRequest<BulkOperationResponse>;
public sealed record BulkDeactivateContactsCommand(Guid UserId, IReadOnlyCollection<Guid> Ids) : IRequest<BulkOperationResponse>;
public sealed record BulkDeleteContactsCommand(Guid UserId, IReadOnlyCollection<Guid> Ids) : IRequest<BulkOperationResponse>;

public sealed class BulkActivateContactsCommandValidator : AbstractValidator<BulkActivateContactsCommand>
{
    public BulkActivateContactsCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Ids)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("A lista de identificadores é obrigatória.")
            .Must(ids => ids.Count > 0).WithMessage("Informe pelo menos um contato para a operação em lote.")
            .Must(ids => ids.Count <= BulkContactsRequestValidator.MaxBatchSize)
                .WithMessage($"A operação em lote suporta no máximo {BulkContactsRequestValidator.MaxBatchSize} contatos por requisição.")
            .Must(ids => ids.All(id => id != Guid.Empty)).WithMessage("A lista contém identificadores de contato inválidos.");
    }
}

public sealed class BulkDeactivateContactsCommandValidator : AbstractValidator<BulkDeactivateContactsCommand>
{
    public BulkDeactivateContactsCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Ids)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("A lista de identificadores é obrigatória.")
            .Must(ids => ids.Count > 0).WithMessage("Informe pelo menos um contato para a operação em lote.")
            .Must(ids => ids.Count <= BulkContactsRequestValidator.MaxBatchSize)
                .WithMessage($"A operação em lote suporta no máximo {BulkContactsRequestValidator.MaxBatchSize} contatos por requisição.")
            .Must(ids => ids.All(id => id != Guid.Empty)).WithMessage("A lista contém identificadores de contato inválidos.");
    }
}

public sealed class BulkDeleteContactsCommandValidator : AbstractValidator<BulkDeleteContactsCommand>
{
    public BulkDeleteContactsCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Ids)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("A lista de identificadores é obrigatória.")
            .Must(ids => ids.Count > 0).WithMessage("Informe pelo menos um contato para a operação em lote.")
            .Must(ids => ids.Count <= BulkContactsRequestValidator.MaxBatchSize)
                .WithMessage($"A operação em lote suporta no máximo {BulkContactsRequestValidator.MaxBatchSize} contatos por requisição.")
            .Must(ids => ids.All(id => id != Guid.Empty)).WithMessage("A lista contém identificadores de contato inválidos.");
    }
}

public sealed class BulkActivateContactsCommandHandler : IRequestHandler<BulkActivateContactsCommand, BulkOperationResponse>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;

    public BulkActivateContactsCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task<BulkOperationResponse> Handle(BulkActivateContactsCommand request, CancellationToken cancellationToken)
    {
        var contacts = await LoadContactsAsync(_writeRepository, request.UserId, request.Ids, cancellationToken);

        foreach (var contact in contacts)
        {
            contact.Activate();
            _writeRepository.Update(contact);
        }

        await _writeRepository.SaveChangesAsync(cancellationToken);

        foreach (var contact in contacts)
        {
            await _eventPublisher.PublishAsync(
                new ContactIntegrationEvent(
                    Guid.NewGuid(), request.UserId, contact.Id, "ContactActivated",
                    contact.Name, contact.Email, contact.Phone, DateTime.UtcNow),
                cancellationToken);
        }

        return new BulkOperationResponse(contacts.Count);
    }

    internal static async Task<IReadOnlyCollection<Contact>> LoadContactsAsync(
        IContactWriteRepository writeRepository,
        Guid userId,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        var distinctIds = ids.Distinct().ToList();
        var contacts = await writeRepository.GetByIdsForUpdateAsync(userId, distinctIds, cancellationToken);

        if (contacts.Count == 0)
            throw new NotFoundException("Nenhum dos contatos informados foi encontrado.");

        return contacts;
    }
}

public sealed class BulkDeactivateContactsCommandHandler : IRequestHandler<BulkDeactivateContactsCommand, BulkOperationResponse>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;

    public BulkDeactivateContactsCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task<BulkOperationResponse> Handle(BulkDeactivateContactsCommand request, CancellationToken cancellationToken)
    {
        var contacts = await BulkActivateContactsCommandHandler.LoadContactsAsync(_writeRepository, request.UserId, request.Ids, cancellationToken);

        foreach (var contact in contacts)
        {
            contact.Deactivate();
            _writeRepository.Update(contact);
        }

        await _writeRepository.SaveChangesAsync(cancellationToken);

        foreach (var contact in contacts)
        {
            await _eventPublisher.PublishAsync(
                new ContactIntegrationEvent(
                    Guid.NewGuid(), request.UserId, contact.Id, "ContactDeactivated",
                    contact.Name, contact.Email, contact.Phone, DateTime.UtcNow),
                cancellationToken);
        }

        return new BulkOperationResponse(contacts.Count);
    }
}

public sealed class BulkDeleteContactsCommandHandler : IRequestHandler<BulkDeleteContactsCommand, BulkOperationResponse>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactEventPublisher _eventPublisher;

    public BulkDeleteContactsCommandHandler(
        IContactWriteRepository writeRepository,
        IContactEventPublisher eventPublisher)
    {
        _writeRepository = writeRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task<BulkOperationResponse> Handle(BulkDeleteContactsCommand request, CancellationToken cancellationToken)
    {
        var contacts = await BulkActivateContactsCommandHandler.LoadContactsAsync(_writeRepository, request.UserId, request.Ids, cancellationToken);

        _writeRepository.DeleteRange(contacts);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        foreach (var contact in contacts)
        {
            await _eventPublisher.PublishAsync(
                new ContactIntegrationEvent(
                    Guid.NewGuid(), request.UserId, contact.Id, "ContactDeleted",
                    contact.Name, contact.Email, contact.Phone, DateTime.UtcNow),
                cancellationToken);
        }

        return new BulkOperationResponse(contacts.Count);
    }
}
