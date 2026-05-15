using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SnipURL.Application.Links;
using SnipURL.Application.Links.DTOs;
using System.Security.Claims;

namespace SnipURL.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("api")]
public class LinksController : ControllerBase
{
    private readonly ILinkService _linkService;
    private readonly IConfiguration _config;

    public LinksController(ILinkService linkService, IConfiguration config)
    {
        _linkService = linkService;
        _config = config;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private string BaseUrl => _config["BaseUrl"] ?? $"{Request.Scheme}://{Request.Host}";

    /// <summary>Shorten a URL</summary>
    [HttpPost]
    [ProducesResponseType(typeof(LinkDto), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Shorten([FromBody] ShortenLinkRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _linkService.ShortenAsync(request, UserId, BaseUrl, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (FluentValidation.ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Get all links for current user (paginated)</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<LinkDto>), 200)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        pageSize = Math.Min(pageSize, 50);
        var result = await _linkService.GetUserLinksAsync(UserId, page, pageSize, BaseUrl, ct);
        return Ok(result);
    }

    /// <summary>Get a specific link by ID</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LinkDto), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _linkService.GetUserLinksAsync(UserId, 1, 1000, BaseUrl, ct);
        var link = result.Items.FirstOrDefault(x => x.Id == id);
        return link == null ? NotFound() : Ok(link);
    }

    /// <summary>Get analytics/stats for a link</summary>
    [HttpGet("{id:guid}/stats")]
    [ProducesResponseType(typeof(LinkStatsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetStats(Guid id, CancellationToken ct)
    {
        var stats = await _linkService.GetStatsAsync(id, UserId, ct);
        return stats == null ? NotFound() : Ok(stats);
    }

    /// <summary>Update a link's title, URL, or expiry</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(LinkDto), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLinkRequest request, CancellationToken ct)
    {
        var result = await _linkService.UpdateAsync(id, request, UserId, BaseUrl, ct);
        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Delete (deactivate) a link</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _linkService.DeleteAsync(id, UserId, ct);
        return deleted ? NoContent() : NotFound();
    }
}
