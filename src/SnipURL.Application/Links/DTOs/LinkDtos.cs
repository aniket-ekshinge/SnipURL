namespace SnipURL.Application.Links.DTOs;

public record LinkDto(
    Guid Id,
    string Code,
    string OriginalUrl,
    string ShortUrl,
    string? Title,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    bool IsActive,
    int TotalClicks
);

public record LinkStatsDto(
    Guid Id,
    string Code,
    string OriginalUrl,
    int TotalClicks,
    int ClicksLast7Days,
    int ClicksLast30Days,
    Dictionary<string, int> ClicksByDay,
    Dictionary<string, int> ClicksByDevice,
    Dictionary<string, int> TopReferrers
);

public record ShortenLinkRequest(
    string OriginalUrl,
    string? CustomAlias,
    DateTime? ExpiresAt,
    string? Title
);

public record UpdateLinkRequest(
    string? OriginalUrl,
    string? Title,
    DateTime? ExpiresAt
);

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrev => Page > 1;
}
