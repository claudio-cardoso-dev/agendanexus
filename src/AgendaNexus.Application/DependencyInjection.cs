using AgendaNexus.Application.Mappings;
using AgendaNexus.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace AgendaNexus.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(ContactProfile).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IContactService, ContactService>();

        return services;
    }
}
