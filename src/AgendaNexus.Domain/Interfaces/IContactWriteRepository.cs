using AgendaNexus.Domain.Entities;

namespace AgendaNexus.Domain.Interfaces;

/// <summary>
/// Repositório de escrita para a entidade Contact (implementado via Entity Framework Core).
/// </summary>
public interface IContactWriteRepository
{
    Task<Contact?> GetByIdForUpdateAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Contact>> GetByIdsForUpdateAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    Task AddAsync(Contact contact, CancellationToken cancellationToken = default);
    void Update(Contact contact);
    void Delete(Contact contact);
    void DeleteRange(IEnumerable<Contact> contacts);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
