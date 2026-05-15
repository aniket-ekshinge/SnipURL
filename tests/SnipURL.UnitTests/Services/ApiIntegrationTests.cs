using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SnipURL.Application.Auth.DTOs;
using SnipURL.Application.Links.DTOs;
using SnipURL.Infrastructure.Persistence;
using Xunit;

namespace SnipURL.UnitTests.Services;

public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Replace SQL Server with in-memory for tests
                var descriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(opt =>
                    opt.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));
            });
        }).CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    private async Task<string> RegisterAndLoginAsync(
        string email = "test@example.com",
        string password = "Test@1234",
        string name = "Test User")
    {
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, password, name));
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.AccessToken;
    }

    [Fact]
    public async Task Register_ValidRequest_Returns201()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("new@test.com", "NewPass@1", "New User"));

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Content.ReadFromJsonAsync<AuthResponse>();
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.User.Email.Should().Be("new@test.com");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns400()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("dup@test.com", "Dup@1234", "Dup User"));

        var res2 = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("dup@test.com", "Dup@1234", "Dup User"));

        res2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("login@test.com", "Right@123", "Login User"));

        var res = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("login@test.com", "Wrong@999"));

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ShortenLink_Authenticated_Returns201()
    {
        var token = await RegisterAndLoginAsync("shorten@test.com");
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var res = await _client.PostAsJsonAsync("/api/links",
            new ShortenLinkRequest("https://google.com", null, null, "Google"));

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var link = await res.Content.ReadFromJsonAsync<LinkDto>();
        link!.OriginalUrl.Should().Be("https://google.com");
        link.Code.Should().HaveLength(7);
    }

    [Fact]
    public async Task ShortenLink_Unauthenticated_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization = null;

        var res = await _client.PostAsJsonAsync("/api/links",
            new ShortenLinkRequest("https://google.com", null, null, null));

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetLinks_Authenticated_ReturnsPaginatedList()
    {
        var token = await RegisterAndLoginAsync("getlinks@test.com");
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Create 3 links
        for (int i = 1; i <= 3; i++)
            await _client.PostAsJsonAsync("/api/links",
                new ShortenLinkRequest($"https://example{i}.com", null, null, null));

        var res = await _client.GetAsync("/api/links?page=1&pageSize=10");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await res.Content.ReadFromJsonAsync<PagedResult<LinkDto>>();
        body!.TotalCount.Should().Be(3);
        body.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task DeleteLink_OwnLink_Returns204()
    {
        var token = await RegisterAndLoginAsync("delete@test.com");
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createRes = await _client.PostAsJsonAsync("/api/links",
            new ShortenLinkRequest("https://todelete.com", null, null, null));
        var link = await createRes.Content.ReadFromJsonAsync<LinkDto>();

        var delRes = await _client.DeleteAsync($"/api/links/{link!.Id}");
        delRes.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
