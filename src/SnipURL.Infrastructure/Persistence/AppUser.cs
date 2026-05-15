using Microsoft.AspNetCore.Identity;

namespace SnipURL.Infrastructure.Persistence;

public class AppUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
