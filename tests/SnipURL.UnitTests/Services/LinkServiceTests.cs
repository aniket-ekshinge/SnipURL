using FluentAssertions;
using FluentValidation;
using Moq;
using SnipURL.Application.Interfaces;
using SnipURL.Application.Links;
using SnipURL.Application.Links.DTOs;
using SnipURL.Domain.Entities;
using SnipURL.Domain.Interfaces;
using Xunit;

namespace SnipURL.UnitTests.Services;

public class LinkServiceTests
{
    private readonly Mock<ILinkRepository> _linkRepoMock = new();
    private readonly Mock<IClickRepository> _clickRepoMock = new();
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly LinkService _sut;
    private const string BaseUrl = "https://snip.io";
    private const string UserId = "user-123";

    public LinkServiceTests()
    {
        _sut = new LinkService(_linkRepoMock.Object, _clickRepoMock.Object, _cacheMock.Object);

        // Default: code doesn't exist → no collision
        _linkRepoMock.Setup(r => r.CodeExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync(false);

        // Cache returns null by default → DB hit
        _cacheMock.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync((string?)null);
    }

    // ──────────────────────────────────────────────
    // ShortenAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task ShortenAsync_ValidUrl_ReturnsLinkDto()
    {
        var request = new ShortenLinkRequest("https://example.com/some/long/path", null, null, "Test");

        var result = await _sut.ShortenAsync(request, UserId, BaseUrl);

        result.Should().NotBeNull();
        result.OriginalUrl.Should().Be("https://example.com/some/long/path");
        result.ShortUrl.Should().StartWith(BaseUrl);
        result.Code.Should().HaveLength(7);
        result.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("ftp://unsupported.com")]
    [InlineData("")]
    public async Task ShortenAsync_InvalidUrl_ThrowsValidationException(string badUrl)
    {
        var request = new ShortenLinkRequest(badUrl, null, null, null);

        await _sut.Invoking(s => s.ShortenAsync(request, UserId, BaseUrl))
            .Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ShortenAsync_WithCustomAlias_UsesAlias()
    {
        _linkRepoMock.Setup(r => r.AliasExistsAsync("my-alias", It.IsAny<CancellationToken>()))
                     .ReturnsAsync(false);

        var request = new ShortenLinkRequest("https://example.com", "my-alias", null, null);
        var result = await _sut.ShortenAsync(request, UserId, BaseUrl);

        result.Code.Should().Be("my-alias");
        result.ShortUrl.Should().Be($"{BaseUrl}/my-alias");
    }

    [Fact]
    public async Task ShortenAsync_DuplicateAlias_ThrowsValidationException()
    {
        _linkRepoMock.Setup(r => r.AliasExistsAsync("taken", It.IsAny<CancellationToken>()))
                     .ReturnsAsync(true);

        var request = new ShortenLinkRequest("https://example.com", "taken", null, null);

        await _sut.Invoking(s => s.ShortenAsync(request, UserId, BaseUrl))
            .Should().ThrowAsync<ValidationException>()
            .WithMessage("*taken*");
    }

    [Fact]
    public async Task ShortenAsync_CachesLinkAfterCreation()
    {
        var request = new ShortenLinkRequest("https://example.com", null, null, null);
        var result = await _sut.ShortenAsync(request, UserId, BaseUrl);

        _cacheMock.Verify(c => c.SetAsync(
            $"link:{result.Code}",
            "https://example.com",
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────
    // ResolveAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task ResolveAsync_CacheHit_ReturnsUrlWithoutDbCall()
    {
        _cacheMock.Setup(c => c.GetAsync("link:abc1234", It.IsAny<CancellationToken>()))
                  .ReturnsAsync("https://cached.com");

        var result = await _sut.ResolveAsync("abc1234", "1.2.3.4", "Mozilla/5.0", null);

        result.Should().Be("https://cached.com");
        // DB should NOT be called for the primary lookup
        _linkRepoMock.Verify(r => r.GetByCodeAsync("abc1234", It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveAsync_CacheMiss_HitsDbAndRepopulatesCache()
    {
        var link = new ShortLink("xyz9999", "https://db-url.com", UserId);

        _linkRepoMock.Setup(r => r.GetByCodeAsync("xyz9999", It.IsAny<CancellationToken>()))
                     .ReturnsAsync(link);

        var result = await _sut.ResolveAsync("xyz9999", null, null, null);

        result.Should().Be("https://db-url.com");
        _cacheMock.Verify(c => c.SetAsync("link:xyz9999", "https://db-url.com",
            It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResolveAsync_UnknownCode_ReturnsNull()
    {
        _linkRepoMock.Setup(r => r.GetByCodeAsync("unknown", It.IsAny<CancellationToken>()))
                     .ReturnsAsync((ShortLink?)null);

        var result = await _sut.ResolveAsync("unknown", null, null, null);

        result.Should().BeNull();
    }

    // ──────────────────────────────────────────────
    // DeleteAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_OwnLink_ReturnsTrueAndInvalidatesCache()
    {
        var link = new ShortLink("delme1", "https://example.com", UserId);
        _linkRepoMock.Setup(r => r.GetByIdAsync(link.Id, It.IsAny<CancellationToken>()))
                     .ReturnsAsync(link);

        var result = await _sut.DeleteAsync(link.Id, UserId);

        result.Should().BeTrue();
        link.IsActive.Should().BeFalse();
        _cacheMock.Verify(c => c.RemoveAsync("link:delme1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_OtherUsersLink_ReturnsFalse()
    {
        var link = new ShortLink("other01", "https://example.com", "other-user");
        _linkRepoMock.Setup(r => r.GetByIdAsync(link.Id, It.IsAny<CancellationToken>()))
                     .ReturnsAsync(link);

        var result = await _sut.DeleteAsync(link.Id, UserId);

        result.Should().BeFalse();
    }
}
