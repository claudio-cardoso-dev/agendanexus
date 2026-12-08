using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Entities;

namespace AgendaNexus.Domain.Interfaces;

/// <summary>
/// Repositório de leitura e paginação para a entidade Contact (implementado via Dapper).
/// </summary>
public interface IContactReadRepository
{
    Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<Contact>> GetPagedAsync(ContactFilter filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Contact>> GetAllAsync(ContactFilter filter, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, Guid? excludeContactId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByPhoneAsync(string normalizedPhone, Guid? excludeContactId = null, CancellationToken cancellationToken = default);
}
