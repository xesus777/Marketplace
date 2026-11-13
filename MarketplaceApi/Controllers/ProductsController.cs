using System.Security.Claims;
using MarketplaceApi.DTO;
using MarketplaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketplaceApi.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ProductService _productService;
    private readonly ReviewAndFavoriteService _reviewService;

    public ProductsController(ProductService productService, ReviewAndFavoriteService reviewService)
    {
        _productService = productService;
        _reviewService = reviewService;
    }

    // просмтор каталога
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice)
    {
        var products = await _productService.GetProductsAsync(search, categoryId, minPrice, maxPrice);
        return Ok(products);
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        return product == null ? NotFound() : Ok(product);
    }

    // управление товарами
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] SaveProductRequest request)
    {
        try
        {
            var created = await _productService.CreateProductAsync(request);
            return Ok(created);
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] SaveProductRequest request)
    {
        try
        {
            var updated = await _productService.UpdateProductAsync(id, request);
            return Ok(updated);
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    // категории
    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCategories()
    {
        return Ok(await _productService.GetCategoriesAsync());
    }

    [HttpPost("categories")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCategory([FromBody] SaveCategoryRequest request)
    {
        try
        {
            return Ok(await _productService.CreateCategoryAsync(request));
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpPut("categories/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] SaveCategoryRequest request)
    {
        try
        {
            await _productService.UpdateCategoryAsync(id, request);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    // отзывы
    [HttpGet("{id}/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReviews(int id)
    {
        return Ok(await _reviewService.GetProductReviewsAsync(id));
    }

    [HttpPost("{id}/reviews")]
    [Authorize]
    public async Task<IActionResult> AddReview(int id, [FromBody] CreateReviewRequest request)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

        try
        {
            await _reviewService.AddOrUpdateReviewAsync(userId, id, request);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpDelete("reviews/{reviewId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteReview(int reviewId)
    {
        try
        {
            await _reviewService.DeleteReviewAsync(reviewId);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }
}
