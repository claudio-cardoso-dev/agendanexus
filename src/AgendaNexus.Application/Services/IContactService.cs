using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Common;

namespace AgendaNexus.Application.Services;

public interface IContactService
{
    Task<PagedResult<ContactResponse>> GetPagedAsync(ContactQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ContactResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ContactResponse> CreateAsync(CreateContactRequest request, CancellationToken cancellationToken = default);
    Task<ContactResponse> UpdateAsync(Guid id, UpdateContactRequest request, CancellationToken cancellationToken = default);
    Task ActivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BulkOperationResponse> BulkActivateAsync(BulkContactsRequest request, CancellationToken cancellationToken = default);
    Task<BulkOperationResponse> BulkDeactivateAsync(BulkContactsRequest request, CancellationToken cancellationToken = default);
    Task<BulkOperationResponse> BulkDeleteAsync(BulkContactsRequest request, CancellationToken cancellationToken = default);
    Task<ExportFileResult> ExportToCsvAsync(ContactQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ExportFileResult> ExportToExcelAsync(ContactQueryParameters parameters, CancellationToken cancellationToken = default);
}
