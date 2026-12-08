using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using FluentValidation;

namespace AgendaNexus.Application.Services;

public sealed class ContactService : IContactService
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IContactReadRepository _readRepository;
    private readonly IContactExporter _exporter;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateContactRequest> _createValidator;
    private readonly IValidator<UpdateContactRequest> _updateValidator;
    private readonly IValidator<ContactQueryParameters> _queryValidator;
    private readonly IValidator<BulkContactsRequest> _bulkValidator;

    public ContactService(
        IContactWriteRepository writeRepository,
        IContactReadRepository readRepository,
        IContactExporter exporter,
        IMapper mapper,
        IValidator<CreateContactRequest> createValidator,
        IValidator<UpdateContactRequest> updateValidator,
        IValidator<ContactQueryParameters> queryValidator,
        IValidator<BulkContactsRequest> bulkValidator)
    {
        _writeRepository = writeRepository;
        _readRepository = readRepository;
        _exporter = exporter;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _queryValidator = queryValidator;
        _bulkValidator = bulkValidator;
    }

    public async Task<PagedResult<ContactResponse>> GetPagedAsync(
        Guid userId,
        ContactQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        await _queryValidator.ValidateAndThrowAsync(parameters, cancellationToken);

        var filter = _mapper.Map<ContactFilter>(parameters);
        var pagedContacts = await _readRepository.GetPagedAsync(userId, filter, cancellationToken);

        return _mapper.Map<PagedResult<ContactResponse>>(pagedContacts);
    }

    public async Task<ContactResponse> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await _readRepository.GetByIdAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), id);

        return _mapper.Map<ContactResponse>(contact);
    }

    public async Task<ContactResponse> CreateAsync(
        Guid userId,
        CreateContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationContext = new ValidationContext<CreateContactRequest>(request);
        validationContext.RootContextData[ValidationRules.UserIdContextKey] = userId;

        var validationResult = await _createValidator.ValidateAsync(validationContext, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var contact = new Contact(userId, request.Name, request.Email, request.Phone, request.HasWhatsApp);

        await _writeRepository.AddAsync(contact, cancellationToken);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ContactResponse>(contact);
    }

    public async Task<ContactResponse> UpdateAsync(
        Guid userId,
        Guid id,
        UpdateContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), id);

        var validationContext = new ValidationContext<UpdateContactRequest>(request);
        validationContext.RootContextData[ValidationRules.UserIdContextKey] = userId;
        validationContext.RootContextData[ValidationRules.ContactIdContextKey] = id;

        var validationResult = await _updateValidator.ValidateAsync(validationContext, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        contact.Update(request.Name, request.Email, request.Phone, request.IsActive, request.HasWhatsApp);

        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ContactResponse>(contact);
    }

    public async Task ActivateAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), id);

        contact.Activate();
        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), id);

        contact.Deactivate();
        _writeRepository.Update(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contact = await _writeRepository.GetByIdForUpdateAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), id);

        _writeRepository.Delete(contact);
        await _writeRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<BulkOperationResponse> BulkActivateAsync(
        Guid userId,
        BulkContactsRequest request,
        CancellationToken cancellationToken = default)
    {
        var contacts = await LoadContactsForBulkOperationAsync(userId, request, cancellationToken);

        foreach (var contact in contacts)
        {
            contact.Activate();
            _writeRepository.Update(contact);
        }

        await _writeRepository.SaveChangesAsync(cancellationToken);
        return new BulkOperationResponse(contacts.Count);
    }

    public async Task<BulkOperationResponse> BulkDeactivateAsync(
        Guid userId,
        BulkContactsRequest request,
        CancellationToken cancellationToken = default)
    {
        var contacts = await LoadContactsForBulkOperationAsync(userId, request, cancellationToken);

        foreach (var contact in contacts)
        {
            contact.Deactivate();
            _writeRepository.Update(contact);
        }

        await _writeRepository.SaveChangesAsync(cancellationToken);
        return new BulkOperationResponse(contacts.Count);
    }

    public async Task<BulkOperationResponse> BulkDeleteAsync(
        Guid userId,
        BulkContactsRequest request,
        CancellationToken cancellationToken = default)
    {
        var contacts = await LoadContactsForBulkOperationAsync(userId, request, cancellationToken);

        _writeRepository.DeleteRange(contacts);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        return new BulkOperationResponse(contacts.Count);
    }

    private async Task<IReadOnlyCollection<Contact>> LoadContactsForBulkOperationAsync(
        Guid userId,
        BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        await _bulkValidator.ValidateAndThrowAsync(request, cancellationToken);

        var distinctIds = request.Ids.Distinct().ToList();
        var contacts = await _writeRepository.GetByIdsForUpdateAsync(userId, distinctIds, cancellationToken);

        if (contacts.Count == 0)
        {
            throw new NotFoundException("Nenhum dos contatos informados foi encontrado.");
        }

        return contacts;
    }

    public async Task<ExportFileResult> ExportToCsvAsync(
        Guid userId,
        ContactQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        await _queryValidator.ValidateAndThrowAsync(parameters, cancellationToken);

        var filter = _mapper.Map<ContactFilter>(parameters);
        var contacts = await _readRepository.GetAllAsync(userId, filter, cancellationToken);

        return _exporter.ExportToCsv(contacts);
    }

    public async Task<ExportFileResult> ExportToExcelAsync(
        Guid userId,
        ContactQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        await _queryValidator.ValidateAndThrowAsync(parameters, cancellationToken);

        var filter = _mapper.Map<ContactFilter>(parameters);
        var contacts = await _readRepository.GetAllAsync(userId, filter, cancellationToken);

        return _exporter.ExportToExcel(contacts);
    }
}
