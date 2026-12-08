using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Common;

namespace AgendaNexus.Application.Services;

public interface IContactService
{
    Task<PagedResult<ContactResponse>> GetPagedAsync(Guid userId, ContactQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ContactResponse> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<ContactResponse> CreateAsync(Guid userId, CreateContactRequest request, CancellationToken cancellationToken = default);
    Task<ContactResponse> UpdateAsync(Guid userId, Guid id, UpdateContactRequest request, CancellationToken cancellationToken = default);
    Task ActivateAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<BulkOperationResponse> BulkActivateAsync(Guid userId, BulkContactsRequest request, CancellationToken cancellationToken = default);
    Task<BulkOperationResponse> BulkDeactivateAsync(Guid userId, BulkContactsRequest request, CancellationToken cancellationToken = default);
    Task<BulkOperationResponse> BulkDeleteAsync(Guid userId, BulkContactsRequest request, CancellationToken cancellationToken = default);
    Task<ExportFileResult> ExportToCsvAsync(Guid userId, ContactQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ExportFileResult> ExportToExcelAsync(Guid userId, ContactQueryParameters parameters, CancellationToken cancellationToken = default);
}
