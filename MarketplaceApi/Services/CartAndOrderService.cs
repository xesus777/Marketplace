using MarketplaceApi.Data;
using MarketplaceApi.DTO;
using MarketplaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceApi.Services;

public class CartAndOrderService
{
    private readonly MarketplaceDbContext _context;

    public CartAndOrderService(MarketplaceDbContext context)
    {
        _context = context;
    }

    public async Task<List<CartItemDto>> GetCartAsync(int userId)
    {
        return await _context.CartItems
            .Include(c => c.Product)
            .Where(c => c.UserId == userId)
            .Select(c => new CartItemDto(
                c.Id,
                c.ProductId,
                c.Product.Name,
                c.Product.Price,
                c.Product.ImagePath,
                c.Quantity,
                c.Product.StockQuantity,
                c.Product.IsAvailable,
                c.Product.Price * c.Quantity
            ))
            .ToListAsync();
    }

    public async Task AddToCartAsync(int userId, AddToCartRequest req)
    {
        if (req.Quantity <= 0)
            throw new Exception("Количество должно быть больше 0");

        var product = await _context.Products.FindAsync(req.ProductId)
            ?? throw new Exception("Товар не найден");

        if (!product.IsAvailable || product.StockQuantity <= 0)
            throw new Exception("Товар недоступен для покупки");

        var existingItem = await _context.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == req.ProductId);

        int newQuantity = (existingItem?.Quantity ?? 0) + req.Quantity;

        if (newQuantity > product.StockQuantity)
            throw new Exception($"На складе доступно только {product.StockQuantity} шт.");

        if (existingItem != null)
        {
            existingItem.Quantity = newQuantity;
        }
        else
        {
            _context.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = req.ProductId,
                Quantity = req.Quantity
            });
        }

        await _context.SaveChangesAsync();
    }

    public async Task UpdateCartQuantityAsync(int userId, int productId, int quantity)
    {
        var item = await _context.CartItems
            .Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId)
            ?? throw new Exception("Товар не найден в корзине");

        if (quantity <= 0)
        {
            _context.CartItems.Remove(item);
        }
        else
        {
            if (quantity > item.Product.StockQuantity)
                throw new Exception($"На складе доступно только {item.Product.StockQuantity} шт.");

            item.Quantity = quantity;
        }

        await _context.SaveChangesAsync();
    }

    public async Task RemoveFromCartAsync(int userId, int productId)
    {
        var item = await _context.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

        if (item != null)
        {
            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
        }
    }

    public async Task MoveFromFavoriteToCartAsync(int userId, int productId)
    {
        await AddToCartAsync(userId, new AddToCartRequest(productId, 1));

        var fav = await _context.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);

        if (fav != null)
        {
            _context.Favorites.Remove(fav);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<OrderResponse> CreateOrderAsync(int userId, CreateOrderRequest req)
    {
        var itemsToBuy = new List<(Product product, int quantity)>();

        if (req.SingleProductId.HasValue)
        {
            var product = await _context.Products.FindAsync(req.SingleProductId.Value)
                ?? throw new Exception("Товар не найден");
            itemsToBuy.Add((product, req.SingleProductQuantity ?? 1));
        }
        else
        {
            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
                throw new Exception("Корзина пуста");

            itemsToBuy = cartItems.Select(c => (c.Product, c.Quantity)).ToList();
        }

        decimal totalAmount = 0;
        foreach (var (product, qty) in itemsToBuy)
        {
            if (!product.IsAvailable || product.StockQuantity < qty)
                throw new Exception($"Товар '{product.Name}' недоступен или его недостаточно на складе");

            totalAmount += product.Price * qty;
        }

        if (totalAmount < 600 && req.DeliveryType == "Delivery")
            throw new Exception("При сумме заказа менее 600 руб. доступен только самовывоз из ПВЗ");

        if (req.DeliveryType == "Pickup" && !req.PickupPointId.HasValue)
            throw new Exception("Выберите пункт выдачи заказов");

        if (req.DeliveryType == "Delivery" && string.IsNullOrWhiteSpace(req.DeliveryAddress))
            throw new Exception("Укажите адрес доставки");

        var initialStatus = await _context.OrderStatuses.FirstAsync(s => s.Name == "Оформлен");

        var order = new Order
        {
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            TotalAmount = totalAmount,
            DeliveryType = req.DeliveryType,
            DeliveryAddress = req.DeliveryType == "Delivery" ? req.DeliveryAddress : null,
            PickupPointId = req.DeliveryType == "Pickup" ? req.PickupPointId : null,
            StatusId = initialStatus.Id
        };

        foreach (var (product, qty) in itemsToBuy)
        {
            product.StockQuantity -= qty;
            order.OrderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = qty,
                PriceAtPurchase = product.Price
            });
        }

        _context.Orders.Add(order);

        if (!req.SingleProductId.HasValue)
        {
            var userCart = _context.CartItems.Where(c => c.UserId == userId);
            _context.CartItems.RemoveRange(userCart);
        }

        await _context.SaveChangesAsync();

        return (await GetOrderByIdAsync(order.Id))!;
    }

    public async Task<List<OrderResponse>> GetUserOrdersAsync(int userId, bool newestFirst = true)
    {
        var query = _context.Orders
            .Include(o => o.User)
            .Include(o => o.Status)
            .Include(o => o.PickupPoint)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .Where(o => o.UserId == userId);

        query = newestFirst
            ? query.OrderByDescending(o => o.CreatedAt)
            : query.OrderBy(o => o.CreatedAt);

        var orders = await query.ToListAsync();
        return orders.Select(MapOrderToResponse).ToList();
    }

    public async Task<List<OrderResponse>> GetAllOrdersAsync()
    {
        var orders = await _context.Orders
            .Include(o => o.User)
            .Include(o => o.Status)
            .Include(o => o.PickupPoint)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return orders.Select(MapOrderToResponse).ToList();
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId)
    {
        var order = await _context.Orders
            .Include(o => o.User)
            .Include(o => o.Status)
            .Include(o => o.PickupPoint)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        return order == null ? null : MapOrderToResponse(order);
    }

    public async Task UpdateOrderStatusAsync(int orderId, int statusId)
    {
        var order = await _context.Orders.FindAsync(orderId)
            ?? throw new Exception("Заказ не найден");
        order.StatusId = statusId;
        await _context.SaveChangesAsync();
    }

    public async Task<List<OrderStatusDto>> GetOrderStatusesAsync()
    {
        return await _context.OrderStatuses
            .Select(s => new OrderStatusDto(s.Id, s.Name))
            .ToListAsync();
    }

    public async Task<List<PickupPointDto>> GetPickupPointsAsync(bool onlyActive = true)
    {
        var query = _context.PickupPoints.AsQueryable();
        if (onlyActive)
            query = query.Where(p => p.IsActive);

        return await query
            .Select(p => new PickupPointDto(p.Id, p.Address, p.WorkingHours, p.IsActive))
            .ToListAsync();
    }

    public async Task<PickupPointDto> CreatePickupPointAsync(SavePickupPointRequest req)
    {
        var pp = new PickupPoint
        {
            Address = req.Address,
            WorkingHours = req.WorkingHours,
            IsActive = req.IsActive
        };
        _context.PickupPoints.Add(pp);
        await _context.SaveChangesAsync();
        return new PickupPointDto(pp.Id, pp.Address, pp.WorkingHours, pp.IsActive);
    }

    public async Task UpdatePickupPointAsync(int id, SavePickupPointRequest req)
    {
        var pp = await _context.PickupPoints.FindAsync(id)
            ?? throw new Exception("ПВЗ не найден");
        pp.Address = req.Address;
        pp.WorkingHours = req.WorkingHours;
        pp.IsActive = req.IsActive;
        await _context.SaveChangesAsync();
    }

    private static OrderResponse MapOrderToResponse(Order o)
    {
        return new OrderResponse(
            o.Id,
            o.UserId,
            o.User.Login,
            o.CreatedAt,
            o.TotalAmount,
            o.DeliveryType,
            o.DeliveryAddress,
            o.PickupPoint?.Address,
            o.StatusId,
            o.Status.Name,
            o.OrderItems.Select(oi => new OrderItemResponse(
            oi.ProductId,
            oi.Product.Name,
            oi.Quantity,
            oi.PriceAtPurchase,
            oi.PriceAtPurchase * oi.Quantity
            )).ToList()
            );
    }
}