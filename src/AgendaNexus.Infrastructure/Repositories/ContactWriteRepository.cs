using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaNexus.Infrastructure.Repositories;

/// <summary>
/// Repositório de escrita utilizando Entity Framework Core + PostgreSQL.
/// </summary>
public sealed class ContactWriteRepository : IContactWriteRepository
{
    private readonly AgendaNexusDbContext _context;

    public ContactWriteRepository(AgendaNexusDbContext context)
    {
        _context = context;
    }

    public Task<Contact?> GetByIdForUpdateAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
        => _context.Contacts.FirstOrDefaultAsync(c => c.UserId == userId && c.Id == id, cancellationToken);

    public async Task<IReadOnlyCollection<Contact>> GetByIdsForUpdateAsync(
        Guid userId,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
        => await _context.Contacts
            .Where(c => c.UserId == userId && ids.Contains(c.Id))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Contact contact, CancellationToken cancellationToken = default)
        => await _context.Contacts.AddAsync(contact, cancellationToken);

    public void Update(Contact contact)
        => _context.Contacts.Update(contact);

    public void Delete(Contact contact)
        => _context.Contacts.Remove(contact);

    public void DeleteRange(IEnumerable<Contact> contacts)
        => _context.Contacts.RemoveRange(contacts);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);
}
