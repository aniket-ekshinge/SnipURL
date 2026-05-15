using SnipURL.Domain.Entities;

namespace SnipURL.Domain.Interfaces;

public interface ILinkRepository
{
    Task<ShortLink?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<ShortLink?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<ShortLink>> GetByUserIdAsync(string userId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountByUserIdAsync(string userId, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    Task<bool> AliasExistsAsync(string alias, CancellationToken ct = default);
    Task AddAsync(ShortLink link, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IClickRepository
{
    Task AddAsync(ClickEvent click, CancellationToken ct = default);
    Task<int> CountByLinkIdAsync(Guid linkId, CancellationToken ct = default);
    Task<IEnumerable<ClickEvent>> GetByLinkIdAsync(Guid linkId, int days = 30, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
