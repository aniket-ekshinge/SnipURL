using Microsoft.EntityFrameworkCore;
using SnipURL.Domain.Entities;
using SnipURL.Domain.Interfaces;

namespace SnipURL.Infrastructure.Persistence.Repositories;

public class LinkRepository : ILinkRepository
{
    private readonly AppDbContext _db;
    public LinkRepository(AppDbContext db) => _db = db;

    public async Task<ShortLink?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        await _db.ShortLinks.FirstOrDefaultAsync(x => x.Code == code && x.IsActive, ct);

    public async Task<ShortLink?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.ShortLinks.FindAsync([id], ct);

    public async Task<IEnumerable<ShortLink>> GetByUserIdAsync(string userId, int page, int pageSize, CancellationToken ct = default) =>
        await _db.ShortLinks
            .Where(x => x.UserId == userId && x.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<int> CountByUserIdAsync(string userId, CancellationToken ct = default) =>
        await _db.ShortLinks.CountAsync(x => x.UserId == userId && x.IsActive, ct);

    public async Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) =>
        await _db.ShortLinks.AnyAsync(x => x.Code == code, ct);

    public async Task<bool> AliasExistsAsync(string alias, CancellationToken ct = default) =>
        await _db.ShortLinks.AnyAsync(x => x.Code == alias, ct);

    public async Task AddAsync(ShortLink link, CancellationToken ct = default) =>
        await _db.ShortLinks.AddAsync(link, ct);

    public async Task SaveChangesAsync(CancellationToken ct = default) =>
        await _db.SaveChangesAsync(ct);
}

public class ClickRepository : IClickRepository
{
    private readonly AppDbContext _db;
    public ClickRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(ClickEvent click, CancellationToken ct = default) =>
        await _db.ClickEvents.AddAsync(click, ct);

    public async Task<int> CountByLinkIdAsync(Guid linkId, CancellationToken ct = default) =>
        await _db.ClickEvents.CountAsync(x => x.LinkId == linkId, ct);

    public async Task<IEnumerable<ClickEvent>> GetByLinkIdAsync(Guid linkId, int days = 30, CancellationToken ct = default) =>
        await _db.ClickEvents
            .Where(x => x.LinkId == linkId && x.ClickedAt >= DateTime.UtcNow.AddDays(-days))
            .OrderByDescending(x => x.ClickedAt)
            .ToListAsync(ct);

    public async Task SaveChangesAsync(CancellationToken ct = default) =>
        await _db.SaveChangesAsync(ct);
}
