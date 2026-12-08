using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Persistence;
using Dapper;

namespace AgendaNexus.Infrastructure.Repositories;

public sealed class ContactAuditReadRepository : IContactAuditReadRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ContactAuditReadRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<ContactAuditLog>> GetRecentAsync(
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id            AS Id,
                contact_id    AS ContactId,
                event_type    AS EventType,
                contact_name  AS ContactName,
                contact_email AS ContactEmail,
                contact_phone AS ContactPhone,
                occurred_at   AS OccurredAt,
                processed_at  AS ProcessedAt
            FROM contact_audit_logs
            ORDER BY occurred_at DESC
            LIMIT @Limit;
            """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, new { Limit = limit }, cancellationToken: cancellationToken);

        return (await connection.QueryAsync<ContactAuditLog>(command)).AsList();
    }
}
