namespace AgendaNexus.Domain.Entities;

public sealed class ContactAuditLog
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ContactId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string ContactName { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public string ContactPhone { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }
    public DateTime ProcessedAt { get; private set; }

    private ContactAuditLog() { }

    public ContactAuditLog(
        Guid userId,
        Guid contactId,
        string eventType,
        string contactName,
        string contactEmail,
        string contactPhone,
        DateTime occurredAt)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        ContactId = contactId;
        EventType = eventType;
        ContactName = contactName;
        ContactEmail = contactEmail;
        ContactPhone = contactPhone;
        OccurredAt = DateTime.SpecifyKind(occurredAt, DateTimeKind.Utc);
        ProcessedAt = DateTime.UtcNow;
    }
}
