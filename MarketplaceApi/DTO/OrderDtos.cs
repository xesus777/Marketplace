namespace MarketplaceApi.DTO;

// пвз
public record PickupPointDto(
    int Id,
    string Address,
    string? WorkingHours,
    bool IsActive
);

public record SavePickupPointRequest(
    string Address,
    string? WorkingHours,
    bool IsActive
);

// корзина
public record CartItemDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal Price,
    string? ImagePath,
    int Quantity,
    int StockQuantity,
    bool IsAvailable,
    decimal TotalPrice
);

public record AddToCartRequest(
    int ProductId,
    int Quantity
);

public record UpdateCartQuantityRequest(
    int Quantity
);

// оформить заказ
public record CreateOrderRequest(
    string DeliveryType, 
    string? DeliveryAddress,
    int? PickupPointId,
    int? SingleProductId, 
    int? SingleProductQuantity
);

// прсомтор истори заказов
public record OrderItemResponse(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal PriceAtPurchase,
    decimal Subtotal
);

public record OrderResponse(
    int Id,
    int UserId,
    string UserLogin,
    DateTime CreatedAt,
    decimal TotalAmount,
    string DeliveryType,
    string? DeliveryAddress,
    string? PickupPointAddress,
    int StatusId,
    string StatusName,
    List<OrderItemResponse> Items
);

public record UpdateOrderStatusRequest(
    int StatusId
);

public record OrderStatusDto(
    int Id,
    string Name
);
