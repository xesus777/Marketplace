using System.Security.Claims;
using MarketplaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketplaceApi.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly ReviewAndFavoriteService _service;

    public FavoritesController(ReviewAndFavoriteService service)
    {
        _service = service;
    }

    private int GetUserId()
    {
        var idStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        return int.Parse(idStr!);
    }

    [HttpGet]
    public async Task<IActionResult> GetMyFavorites()
    {
        return Ok(await _service.GetFavoritesAsync(GetUserId()));
    }

    [HttpPost("{productId}")]
    public async Task<IActionResult> Add(int productId)
    {
        await _service.AddToFavoritesAsync(GetUserId(), productId);
        return Ok();
    }

    [HttpDelete("{productId}")]
    public async Task<IActionResult> Remove(int productId)
    {
        await _service.RemoveFromFavoritesAsync(GetUserId(), productId);
        return Ok();
    }
}
