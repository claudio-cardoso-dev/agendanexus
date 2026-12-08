using AgendaNexus.Domain.Entities;

namespace AgendaNexus.Domain.Interfaces;

public interface IContactAuditReadRepository
{
    Task<IReadOnlyCollection<ContactAuditLog>> GetRecentAsync(Guid userId, int limit = 50, CancellationToken cancellationToken = default);
}
