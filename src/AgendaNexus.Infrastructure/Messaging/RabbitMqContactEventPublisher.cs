using System.Text;
using System.Text.Json;
using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace AgendaNexus.Infrastructure.Messaging;

public sealed class RabbitMqContactEventPublisher : IContactEventPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqContactEventPublisher> _logger;
    private readonly object _syncLock = new();
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqContactEventPublisher(
        IOptions<RabbitMqSettings> options,
        ILogger<RabbitMqContactEventPublisher> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public Task PublishAsync(ContactIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
        {
            _logger.LogDebug(
                "RabbitMQ desabilitado; evento {EventType} do contato {ContactId} ignorado.",
                integrationEvent.EventType,
                integrationEvent.ContactId);
            return Task.CompletedTask;
        }

        try
        {
            lock (_syncLock)
            {
                EnsureChannel();

                var routingKey = $"contact.{integrationEvent.EventType.ToLowerInvariant()}";
                var payload = JsonSerializer.Serialize(integrationEvent, JsonOptions);
                var body = Encoding.UTF8.GetBytes(payload);

                var properties = _channel!.CreateBasicProperties();
                properties.Persistent = true;
                properties.ContentType = "application/json";
                properties.MessageId = integrationEvent.EventId.ToString();
                properties.Timestamp = new AmqpTimestamp(new DateTimeOffset(integrationEvent.OccurredAt).ToUnixTimeSeconds());

                _channel.BasicPublish(
                    exchange: _settings.ExchangeName,
                    routingKey: routingKey,
                    basicProperties: properties,
                    body: body);
            }

            _logger.LogInformation(
                "Evento {EventType} publicado no RabbitMQ (exchange: {Exchange}, contactId: {ContactId}).",
                integrationEvent.EventType,
                _settings.ExchangeName,
                integrationEvent.ContactId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Falha ao publicar evento {EventType} no RabbitMQ para o contato {ContactId}.",
                integrationEvent.EventType,
                integrationEvent.ContactId);
        }

        return Task.CompletedTask;
    }

    private void EnsureChannel()
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
            return;

        DisposeConnection();

        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection("agendanexus-publisher");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);
    }

    private void DisposeConnection()
    {
        try { _channel?.Dispose(); } catch { /* ignore */ }
        try { _connection?.Dispose(); } catch { /* ignore */ }
        _channel = null;
        _connection = null;
    }

    public void Dispose()
    {
        lock (_syncLock)
        {
            DisposeConnection();
        }
    }
}
