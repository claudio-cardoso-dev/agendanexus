using AgendaNexus.Application.DTOs;

namespace AgendaNexus.Application.Interfaces;

public interface IContactEventPublisher
{
    Task PublishAsync(ContactIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}
