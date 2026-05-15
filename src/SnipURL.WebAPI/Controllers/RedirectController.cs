using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SnipURL.Application.Links;

namespace SnipURL.WebAPI.Controllers;

[ApiController]
[EnableRateLimiting("redirect")]
public class RedirectController : ControllerBase
{
    private readonly ILinkService _linkService;

    public RedirectController(ILinkService linkService) => _linkService = linkService;

    /// <summary>Resolve a short code and redirect</summary>
    [HttpGet("/{code}")]
    public async Task<IActionResult> Redirect(string code, CancellationToken ct)
    {
        // Skip static files / swagger / api routes
        if (code.StartsWith("api") || code.StartsWith("api-docs") ||
            code.StartsWith("swagger") || code == "favicon.ico")
            return NotFound();

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers.UserAgent.ToString();
        var referrer = Request.Headers.Referer.ToString();

        var url = await _linkService.ResolveAsync(code, ip, ua, referrer, ct);

        if (url == null)
            return NotFound(new { error = $"Short link '{code}' not found or has expired." });

        return RedirectPermanent(url);
    }
}
