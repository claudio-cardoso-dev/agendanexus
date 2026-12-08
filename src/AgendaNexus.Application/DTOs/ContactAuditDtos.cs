namespace AgendaNexus.Application.DTOs;

public sealed record ContactIntegrationEvent(
    Guid EventId,
    Guid UserId,
    Guid ContactId,
    string EventType,
    string ContactName,
    string ContactEmail,
    string ContactPhone,
    DateTime OccurredAt);

public sealed record ContactAuditLogResponse(
    Guid Id,
    Guid ContactId,
    string EventType,
    string ContactName,
    string ContactEmail,
    string ContactPhone,
    DateTime OccurredAt,
    DateTime ProcessedAt);
