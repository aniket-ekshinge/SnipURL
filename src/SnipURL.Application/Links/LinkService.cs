using FluentValidation;
using SnipURL.Application.Common;
using SnipURL.Application.Interfaces;
using SnipURL.Application.Links.DTOs;
using SnipURL.Domain.Entities;
using SnipURL.Domain.Interfaces;

namespace SnipURL.Application.Links;

public interface ILinkService
{
    Task<LinkDto> ShortenAsync(ShortenLinkRequest request, string? userId, string baseUrl, CancellationToken ct = default);
    Task<string?> ResolveAsync(string code, string? ip, string? userAgent, string? referrer, CancellationToken ct = default);
    Task<PagedResult<LinkDto>> GetUserLinksAsync(string userId, int page, int pageSize, string baseUrl, CancellationToken ct = default);
    Task<LinkStatsDto?> GetStatsAsync(Guid id, string userId, CancellationToken ct = default);
    Task<LinkDto?> UpdateAsync(Guid id, UpdateLinkRequest request, string userId, string baseUrl, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default);
}

public class LinkService : ILinkService
{
    private readonly ILinkRepository _links;
    private readonly IClickRepository _clicks;
    private readonly ICacheService _cache;

    public LinkService(ILinkRepository links, IClickRepository clicks, ICacheService cache)
    {
        _links = links;
        _clicks = clicks;
        _cache = cache;
    }

    public async Task<LinkDto> ShortenAsync(ShortenLinkRequest request, string? userId, string baseUrl, CancellationToken ct = default)
    {
        // Validate URL
        if (!Uri.TryCreate(request.OriginalUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "http" && uri.Scheme != "https"))
            throw new ValidationException("Invalid URL. Must be a valid http/https URL.");

        string code;
        if (!string.IsNullOrWhiteSpace(request.CustomAlias))
        {
            if (await _links.AliasExistsAsync(request.CustomAlias, ct))
                throw new ValidationException($"Alias '{request.CustomAlias}' is already taken.");
            code = request.CustomAlias;
        }
        else
        {
            // Generate unique code
            do { code = ShortCodeGenerator.Generate(); }
            while (await _links.CodeExistsAsync(code, ct));
        }

        var link = new ShortLink(code, request.OriginalUrl, userId,
            request.CustomAlias, request.ExpiresAt, request.Title);

        await _links.AddAsync(link, ct);
        await _links.SaveChangesAsync(ct);

        // Cache it immediately
        await _cache.SetAsync($"link:{code}", request.OriginalUrl, TimeSpan.FromHours(24), ct);

        return ToDto(link, baseUrl, 0);
    }

    public async Task<string?> ResolveAsync(string code, string? ip, string? userAgent, string? referrer, CancellationToken ct = default)
    {
        // Check cache first (fast path)
        var cachedUrl = await _cache.GetAsync($"link:{code}", ct);
        if (cachedUrl != null)
        {
            // Track click in background (fire & forget style - still awaited for demo)
            _ = TrackClickAsync(code, ip, userAgent, referrer, ct);
            return cachedUrl;
        }

        // Cache miss — hit database
        var link = await _links.GetByCodeAsync(code, ct);
        if (link == null || !link.IsActive || link.IsExpired()) return null;

        // Re-populate cache
        await _cache.SetAsync($"link:{code}", link.OriginalUrl, TimeSpan.FromHours(24), ct);

        _ = TrackClickAsync(code, ip, userAgent, referrer, ct);
        return link.OriginalUrl;
    }

    private async Task TrackClickAsync(string code, string? ip, string? userAgent, string? referrer, CancellationToken ct)
    {
        var link = await _links.GetByCodeAsync(code, ct);
        if (link == null) return;
        var click = new ClickEvent(link.Id, ip, userAgent, referrer);
        await _clicks.AddAsync(click, ct);
        await _clicks.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<LinkDto>> GetUserLinksAsync(string userId, int page, int pageSize, string baseUrl, CancellationToken ct = default)
    {
        var total = await _links.CountByUserIdAsync(userId, ct);
        var items = await _links.GetByUserIdAsync(userId, page, pageSize, ct);

        var dtos = new List<LinkDto>();
        foreach (var link in items)
        {
            var clickCount = await _clicks.CountByLinkIdAsync(link.Id, ct);
            dtos.Add(ToDto(link, baseUrl, clickCount));
        }

        return new PagedResult<LinkDto>(dtos, total, page, pageSize);
    }

    public async Task<LinkStatsDto?> GetStatsAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var link = await _links.GetByIdAsync(id, ct);
        if (link == null || link.UserId != userId) return null;

        var events = (await _clicks.GetByLinkIdAsync(link.Id, 30, ct)).ToList();
        var now = DateTime.UtcNow;

        var byDay = events
            .GroupBy(e => e.ClickedAt.Date.ToString("yyyy-MM-dd"))
            .ToDictionary(g => g.Key, g => g.Count());

        var byDevice = events
            .GroupBy(e => e.DeviceType ?? "Unknown")
            .ToDictionary(g => g.Key, g => g.Count());

        var topReferrers = events
            .Where(e => !string.IsNullOrEmpty(e.Referrer))
            .GroupBy(e => e.Referrer!)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .ToDictionary(g => g.Key, g => g.Count());

        return new LinkStatsDto(
            link.Id, link.Code, link.OriginalUrl,
            events.Count,
            events.Count(e => e.ClickedAt >= now.AddDays(-7)),
            events.Count(e => e.ClickedAt >= now.AddDays(-30)),
            byDay, byDevice, topReferrers
        );
    }

    public async Task<LinkDto?> UpdateAsync(Guid id, UpdateLinkRequest request, string userId, string baseUrl, CancellationToken ct = default)
    {
        var link = await _links.GetByIdAsync(id, ct);
        if (link == null || link.UserId != userId) return null;

        link.Update(request.OriginalUrl, request.Title, request.ExpiresAt);
        await _links.SaveChangesAsync(ct);

        // Invalidate cache
        await _cache.RemoveAsync($"link:{link.Code}", ct);

        var clickCount = await _clicks.CountByLinkIdAsync(link.Id, ct);
        return ToDto(link, baseUrl, clickCount);
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var link = await _links.GetByIdAsync(id, ct);
        if (link == null || link.UserId != userId) return false;

        link.Deactivate();
        await _links.SaveChangesAsync(ct);
        await _cache.RemoveAsync($"link:{link.Code}", ct);
        return true;
    }

    private static LinkDto ToDto(ShortLink link, string baseUrl, int clicks) =>
        new(link.Id, link.Code, link.OriginalUrl,
            $"{baseUrl}/{link.Code}", link.Title,
            link.CreatedAt, link.ExpiresAt, link.IsActive, clicks);
}
