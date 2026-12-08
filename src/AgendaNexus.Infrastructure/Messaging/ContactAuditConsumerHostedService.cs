using System.Text;
using System.Text.Json;
using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace AgendaNexus.Infrastructure.Messaging;

public sealed class ContactAuditConsumerHostedService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RabbitMqSettings _settings;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ContactAuditConsumerHostedService> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public ContactAuditConsumerHostedService(
        IOptions<RabbitMqSettings> options,
        IServiceScopeFactory scopeFactory,
        ILogger<ContactAuditConsumerHostedService> logger)
    {
        _settings = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("Consumer RabbitMQ desabilitado (RabbitMq:Enabled = false).");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ConnectAndStartConsuming(stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Não foi possível conectar ao RabbitMQ em {Host}:{Port}. Nova tentativa em 5 segundos...",
                    _settings.HostName,
                    _settings.Port);

                CleanupConnection();
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private void ConnectAndStartConsuming(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection("agendanexus-audit-consumer");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        _channel.QueueDeclare(
            queue: _settings.AuditQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false);

        _channel.QueueBind(
            queue: _settings.AuditQueueName,
            exchange: _settings.ExchangeName,
            routingKey: "contact.#");

        _channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, eventArgs) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                var integrationEvent = JsonSerializer.Deserialize<ContactIntegrationEvent>(json, JsonOptions);

                if (integrationEvent is not null)
                {
                    await PersistAuditLogAsync(integrationEvent, stoppingToken);
                }

                _channel?.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem de auditoria do RabbitMQ.");
                _channel?.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: false);
            }
        };

        _channel.BasicConsume(
            queue: _settings.AuditQueueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation(
            "Consumer RabbitMQ ativo na fila '{Queue}' (exchange '{Exchange}').",
            _settings.AuditQueueName,
            _settings.ExchangeName);
    }

    private async Task PersistAuditLogAsync(
        ContactIntegrationEvent integrationEvent,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AgendaNexusDbContext>();

        var auditLog = new ContactAuditLog(
            integrationEvent.UserId,
            integrationEvent.ContactId,
            integrationEvent.EventType,
            integrationEvent.ContactName,
            integrationEvent.ContactEmail,
            integrationEvent.ContactPhone,
            integrationEvent.OccurredAt);

        await dbContext.ContactAuditLogs.AddAsync(auditLog, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void CleanupConnection()
    {
        try { _channel?.Dispose(); } catch { /* ignore */ }
        try { _connection?.Dispose(); } catch { /* ignore */ }
        _channel = null;
        _connection = null;
    }

    public override void Dispose()
    {
        CleanupConnection();
        base.Dispose();
    }
}
