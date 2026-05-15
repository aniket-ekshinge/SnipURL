using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SnipURL.Domain.Entities;

namespace SnipURL.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ShortLink> ShortLinks => Set<ShortLink>();
    public DbSet<ClickEvent> ClickEvents => Set<ClickEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ShortLink
        builder.Entity<ShortLink>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.Property(x => x.OriginalUrl).HasMaxLength(2048).IsRequired();
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.CustomAlias).HasMaxLength(50);
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.IsActive);

            e.HasMany(x => x.ClickEvents)
             .WithOne(x => x.Link)
             .HasForeignKey(x => x.LinkId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ClickEvent
        builder.Entity<ClickEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityColumn();
            e.Property(x => x.IpAddress).HasMaxLength(45);
            e.Property(x => x.UserAgent).HasMaxLength(512);
            e.Property(x => x.Referrer).HasMaxLength(512);
            e.Property(x => x.Country).HasMaxLength(2);
            e.Property(x => x.DeviceType).HasMaxLength(20);
            e.HasIndex(x => x.LinkId);
            e.HasIndex(x => x.ClickedAt);
        });
    }
}
