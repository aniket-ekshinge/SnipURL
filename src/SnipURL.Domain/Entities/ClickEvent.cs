namespace SnipURL.Domain.Entities;

public class ClickEvent
{
    public long Id { get; private set; }
    public Guid LinkId { get; private set; }
    public DateTime ClickedAt { get; private set; } = DateTime.UtcNow;
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public string? Referrer { get; private set; }
    public string? Country { get; private set; }
    public string? DeviceType { get; private set; } // Desktop / Mobile / Tablet

    // Navigation
    public ShortLink? Link { get; private set; }

    private ClickEvent() { }

    public ClickEvent(Guid linkId, string? ipAddress, string? userAgent,
        string? referrer, string? country = null)
    {
        LinkId = linkId;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        Referrer = referrer;
        Country = country;
        DeviceType = DetectDevice(userAgent);
    }

    private static string DetectDevice(string? ua)
    {
        if (string.IsNullOrEmpty(ua)) return "Unknown";
        var lower = ua.ToLower();
        if (lower.Contains("mobile") || lower.Contains("android") || lower.Contains("iphone")) return "Mobile";
        if (lower.Contains("tablet") || lower.Contains("ipad")) return "Tablet";
        return "Desktop";
    }
}
