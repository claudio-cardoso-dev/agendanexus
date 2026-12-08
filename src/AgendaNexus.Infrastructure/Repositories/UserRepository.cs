using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaNexus.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AgendaNexusDbContext _context;

    public UserRepository(AgendaNexusDbContext context)
    {
        _context = context;
    }

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => _context.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
        => await _context.Users.AddAsync(user, cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);
}
