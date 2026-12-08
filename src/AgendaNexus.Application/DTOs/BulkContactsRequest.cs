namespace AgendaNexus.Application.DTOs;

public sealed record BulkContactsRequest(IReadOnlyCollection<Guid> Ids);
