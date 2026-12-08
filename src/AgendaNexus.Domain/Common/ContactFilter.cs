namespace AgendaNexus.Domain.Common;

public sealed record ContactFilter(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    bool? IsActive = null,
    string? SortBy = "name",
    bool SortDescending = false,
    IReadOnlyCollection<Guid>? Ids = null);
