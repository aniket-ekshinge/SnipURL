using Microsoft.Extensions.Caching.Distributed;
using SnipURL.Application.Interfaces;

namespace SnipURL.Infrastructure.Cache;

public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    public RedisCacheService(IDistributedCache cache) => _cache = cache;

    public async Task<string?> GetAsync(string key, CancellationToken ct = default)
    {
        try { return await _cache.GetStringAsync(key, ct); }
        catch { return null; } // Redis down — degrade gracefully
    }

    public async Task SetAsync(string key, string value, TimeSpan? expiry = null, CancellationToken ct = default)
    {
        try
        {
            var opts = new DistributedCacheEntryOptions();
            if (expiry.HasValue) opts.SetAbsoluteExpiration(expiry.Value);
            else opts.SetSlidingExpiration(TimeSpan.FromHours(1));
            await _cache.SetStringAsync(key, value, opts, ct);
        }
        catch { /* fail silently */ }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try { await _cache.RemoveAsync(key, ct); }
        catch { /* fail silently */ }
    }
}
