using System.Text;
using System.Text.RegularExpressions;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Persistence;
using Dapper;

namespace AgendaNexus.Infrastructure.Repositories;

/// <summary>
/// Repositório de leitura e paginação utilizando Dapper + PostgreSQL.
/// </summary>
public sealed partial class ContactReadRepository : IContactReadRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ContactReadRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id          AS Id,
                name        AS Name,
                email       AS Email,
                phone       AS Phone,
                created_at    AS CreatedAt,
                updated_at    AS UpdatedAt,
                is_active     AS IsActive,
                has_whatsapp  AS HasWhatsApp
            FROM contacts
            WHERE id = @Id;
            """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<Contact>(command);
    }

    public async Task<PagedResult<Contact>> GetPagedAsync(ContactFilter filter, CancellationToken cancellationToken = default)
    {
        var (whereSql, parameters, orderByColumn, sortDirection) = BuildQueryComponents(filter);

        var offset = (filter.PageNumber - 1) * filter.PageSize;
        parameters.Add("PageSize", filter.PageSize);
        parameters.Add("Offset", offset);

        var sqlBuilder = new StringBuilder();
        sqlBuilder.AppendLine($"SELECT COUNT(*) FROM contacts {whereSql};");
        sqlBuilder.AppendLine($"""
            SELECT
                id          AS Id,
                name        AS Name,
                email       AS Email,
                phone       AS Phone,
                created_at    AS CreatedAt,
                updated_at    AS UpdatedAt,
                is_active     AS IsActive,
                has_whatsapp  AS HasWhatsApp
            FROM contacts
            {whereSql}
            ORDER BY {orderByColumn} {sortDirection}, id ASC
            LIMIT @PageSize OFFSET @Offset;
            """);

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sqlBuilder.ToString(), parameters, cancellationToken: cancellationToken);

        using var multi = await connection.QueryMultipleAsync(command);
        var totalCount = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<Contact>()).AsList();

        return new PagedResult<Contact>
        {
            Items = items,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IReadOnlyCollection<Contact>> GetAllAsync(ContactFilter filter, CancellationToken cancellationToken = default)
    {
        var (whereSql, parameters, orderByColumn, sortDirection) = BuildQueryComponents(filter);

        var sql = $"""
            SELECT
                id          AS Id,
                name        AS Name,
                email       AS Email,
                phone       AS Phone,
                created_at    AS CreatedAt,
                updated_at    AS UpdatedAt,
                is_active     AS IsActive,
                has_whatsapp  AS HasWhatsApp
            FROM contacts
            {whereSql}
            ORDER BY {orderByColumn} {sortDirection}, id ASC;
            """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, parameters, cancellationToken: cancellationToken);

        return (await connection.QueryAsync<Contact>(command)).AsList();
    }

    private static (string WhereSql, DynamicParameters Parameters, string OrderByColumn, string SortDirection) BuildQueryComponents(
        ContactFilter filter)
    {
        var whereClauses = new List<string>();
        var parameters = new DynamicParameters();

        if (filter.Ids is { Count: > 0 })
        {
            whereClauses.Add("id = ANY(@Ids)");
            parameters.Add("Ids", filter.Ids.Distinct().ToArray());
        }
        else
        {
            if (filter.IsActive.HasValue)
            {
                whereClauses.Add("is_active = @IsActive");
                parameters.Add("IsActive", filter.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var trimmedSearch = filter.Search.Trim();
                parameters.Add("Search", $"%{trimmedSearch}%");

                var phoneDigits = ExtractPhoneSearchDigits(trimmedSearch);
                if (!string.IsNullOrEmpty(phoneDigits))
                {
                    parameters.Add("PhoneSearch", $"%{phoneDigits}%");
                    whereClauses.Add("(name ILIKE @Search OR email ILIKE @Search OR phone ILIKE @PhoneSearch)");
                }
                else
                {
                    whereClauses.Add("(name ILIKE @Search OR email ILIKE @Search OR phone ILIKE @Search)");
                }
            }
        }

        var whereSql = whereClauses.Count > 0
            ? $"WHERE {string.Join(" AND ", whereClauses)}"
            : string.Empty;

        var orderByColumn = ResolveOrderByColumn(filter.SortBy);
        var sortDirection = filter.SortDescending ? "DESC" : "ASC";

        return (whereSql, parameters, orderByColumn, sortDirection);
    }

    public async Task<bool> ExistsByEmailAsync(
        string normalizedEmail,
        Guid? excludeContactId = null,
        CancellationToken cancellationToken = default)
    {
        var sql = excludeContactId.HasValue
            ? "SELECT EXISTS (SELECT 1 FROM contacts WHERE email = @Email AND id <> @ExcludeId);"
            : "SELECT EXISTS (SELECT 1 FROM contacts WHERE email = @Email);";

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(
            sql,
            new { Email = normalizedEmail, ExcludeId = excludeContactId },
            cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(command);
    }

    public async Task<bool> ExistsByPhoneAsync(
        string normalizedPhone,
        Guid? excludeContactId = null,
        CancellationToken cancellationToken = default)
    {
        var sql = excludeContactId.HasValue
            ? "SELECT EXISTS (SELECT 1 FROM contacts WHERE phone = @Phone AND id <> @ExcludeId);"
            : "SELECT EXISTS (SELECT 1 FROM contacts WHERE phone = @Phone);";

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(
            sql,
            new { Phone = normalizedPhone, ExcludeId = excludeContactId },
            cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(command);
    }

    private static string ResolveOrderByColumn(string? sortBy)
        => sortBy?.Trim().ToLowerInvariant() switch
        {
            "email" => "email",
            "createdat" => "created_at",
            "updatedat" => "updated_at",
            "isactive" => "is_active",
            _ => "name"
        };

    /// <summary>
    /// Extrai dígitos para busca por telefone somente quando o termo contém apenas dígitos
    /// e caracteres de formatação telefônica (evitando falso positivo em buscas como "maria 2").
    /// </summary>
    public static string? ExtractPhoneSearchDigits(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return null;

        var trimmed = search.Trim();
        if (!PhoneSearchPattern().IsMatch(trimmed))
            return null;

        var digits = Contact.NormalizePhone(trimmed);
        return string.IsNullOrEmpty(digits) ? null : digits;
    }

    [GeneratedRegex(@"^\+?[\d\s().-]+$")]
    private static partial Regex PhoneSearchPattern();
}
