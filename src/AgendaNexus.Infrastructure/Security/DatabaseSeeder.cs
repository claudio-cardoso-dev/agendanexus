using AgendaNexus.Application.Interfaces;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AgendaNexus.Infrastructure.Security;

public static class DatabaseSeeder
{
    public static async Task SeedDefaultAdminAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Auth:SeedDefaultAdmin"))
            return;

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AgendaNexusDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();

        var adminEmail = configuration["Auth:DefaultAdminEmail"] ?? "admin@agendanexus.com";
        var adminPassword = configuration["Auth:DefaultAdminPassword"] ?? "Admin@123";
        var normalizedEmail = Contact.NormalizeEmail(adminEmail);

        var exists = await dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (exists) return;

        var admin = new User("Administrador", normalizedEmail, "Admin");
        admin.SetPasswordHash(passwordHasher.HashPassword(admin, adminPassword));

        await dbContext.Users.AddAsync(admin, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
