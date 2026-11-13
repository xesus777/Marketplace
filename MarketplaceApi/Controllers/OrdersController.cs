using System.Security.Claims;
using MarketplaceApi.DTO;
using MarketplaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketplaceApi.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly CartAndOrderService _service;

    public OrdersController(CartAndOrderService service)
    {
        _service = service;
    }

    private int GetUserId()
    {
        var idStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        return int.Parse(idStr!);
    }

    // уорзина

    [HttpGet("cart")]
    public async Task<IActionResult> GetCart()
    {
        return Ok(await _service.GetCartAsync(GetUserId()));
    }

    [HttpPost("cart")]
    public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
    {
        try
        {
            await _service.AddToCartAsync(GetUserId(), request);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpPut("cart/{productId}")]
    public async Task<IActionResult> UpdateCartQuantity(int productId, [FromBody] UpdateCartQuantityRequest request)
    {
        try
        {
            await _service.UpdateCartQuantityAsync(GetUserId(), productId, request.Quantity);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpDelete("cart/{productId}")]
    public async Task<IActionResult> RemoveFromCart(int productId)
    {
        await _service.RemoveFromCartAsync(GetUserId(), productId);
        return Ok();
    }

    [HttpPost("cart/from-favorite/{productId}")]
    public async Task<IActionResult> MoveFromFavoriteToCart(int productId)
    {
        try
        {
            await _service.MoveFromFavoriteToCartAsync(GetUserId(), productId);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    // заказы

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        try
        {
            var order = await _service.CreateOrderAsync(GetUserId(), request);
            return Ok(order);
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyOrders([FromQuery] bool newestFirst = true)
    {
        return Ok(await _service.GetUserOrdersAsync(GetUserId(), newestFirst));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var order = await _service.GetOrderByIdAsync(id);
        return order == null ? NotFound() : Ok(order);
    }

    // управ закказми
    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllOrders()
    {
        return Ok(await _service.GetAllOrdersAsync());
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        try
        {
            await _service.UpdateOrderStatusAsync(id, request.StatusId);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }

    [HttpGet("statuses")]
    [AllowAnonymous]
    public async Task<IActionResult> GetStatuses()
    {
        return Ok(await _service.GetOrderStatusesAsync());
    }

    // пвз

    [HttpGet("pickup-points")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPickupPoints([FromQuery] bool onlyActive = true)
    {
        return Ok(await _service.GetPickupPointsAsync(onlyActive));
    }

    [HttpPost("pickup-points")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreatePickupPoint([FromBody] SavePickupPointRequest request)
    {
        return Ok(await _service.CreatePickupPointAsync(request));
    }

    [HttpPut("pickup-points/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdatePickupPoint(int id, [FromBody] SavePickupPointRequest request)
    {
        try
        {
            await _service.UpdatePickupPointAsync(id, request);
            return Ok();
        }
        catch (Exception ex) { return BadRequest(new { Error = ex.Message }); }
    }
}
