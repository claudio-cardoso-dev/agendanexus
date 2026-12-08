using AgendaNexus.Application.Interfaces;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Exports;
using AgendaNexus.Infrastructure.Messaging;
using AgendaNexus.Infrastructure.Persistence;
using AgendaNexus.Infrastructure.Repositories;
using AgendaNexus.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AgendaNexus.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "A connection string 'DefaultConnection' não foi encontrada nas configurações.");

        services.AddDbContext<AgendaNexusDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(AgendaNexusDbContext).Assembly.FullName)));

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));

        services.AddSingleton<IDbConnectionFactory>(_ => new NpgsqlConnectionFactory(connectionString));
        services.AddSingleton<IContactExporter, ContactExporter>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<IContactEventPublisher, RabbitMqContactEventPublisher>();
        services.AddScoped<IContactWriteRepository, ContactWriteRepository>();
        services.AddScoped<IContactReadRepository, ContactReadRepository>();
        services.AddScoped<IContactAuditReadRepository, ContactAuditReadRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddHostedService<ContactAuditConsumerHostedService>();

        return services;
    }
}
