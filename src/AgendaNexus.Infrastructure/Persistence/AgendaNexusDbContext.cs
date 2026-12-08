using AgendaNexus.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgendaNexus.Infrastructure.Persistence;

public sealed class AgendaNexusDbContext : DbContext
{
    public AgendaNexusDbContext(DbContextOptions<AgendaNexusDbContext> options)
        : base(options)
    {
    }

    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ContactAuditLog> ContactAuditLogs => Set<ContactAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AgendaNexusDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
