using SnipURL.Domain.Common;

namespace SnipURL.Domain.Entities;

public class ShortLink : BaseEntity
{
    public string Code { get; private set; } = string.Empty;
    public string OriginalUrl { get; private set; } = string.Empty;
    public string? UserId { get; private set; }
    public string? CustomAlias { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Title { get; private set; }

    // Navigation
    public ICollection<ClickEvent> ClickEvents { get; private set; } = new List<ClickEvent>();

    // EF constructor
    private ShortLink() { }

    public ShortLink(string code, string originalUrl, string? userId = null,
        string? customAlias = null, DateTime? expiresAt = null, string? title = null)
    {
        Code = code;
        OriginalUrl = originalUrl;
        UserId = userId;
        CustomAlias = customAlias;
        ExpiresAt = expiresAt;
        Title = title ?? TryGetTitle(originalUrl);
    }

    public void Deactivate()
    {
        IsActive = false;
        SetUpdated();
    }

    public void Update(string? originalUrl, string? title, DateTime? expiresAt)
    {
        if (!string.IsNullOrWhiteSpace(originalUrl)) OriginalUrl = originalUrl;
        if (title != null) Title = title;
        ExpiresAt = expiresAt;
        SetUpdated();
    }

    public bool IsExpired() => ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow;

    private static string? TryGetTitle(string url)
    {
        try { return new Uri(url).Host; }
        catch { return null; }
    }
}
