namespace MarketplaceWpf.Models;


public record UserRegisterRequest(string Login, string Password, string ConfirmPassword);
public record UserLoginRequest(string Login, string Password);
public record AuthResponse(string Token, int UserId, string Login, string Role);


public record CategoryDto(int Id, string Name);
public record SaveCategoryRequest(string Name);

public record ProductResponse(
    int Id,
    string Name,
    decimal Price,
    string? Description,
    int CategoryId,
    string CategoryName,
    string? ImagePath,
    double AverageRating,
    int ReviewsCount,
    int StockQuantity,
    int? PackQuantity,
    bool IsAvailable
);

public record SaveProductRequest(
    string Name,
    decimal Price,
    string? Description,
    int CategoryId,
    string? ImagePath,
    int StockQuantity,
    int? PackQuantity,
    bool IsAvailable
);


public record ReviewResponse(
    int Id,
    int UserId,
    string UserLogin,
    int Rating,
    string? Comment,
    DateTime CreatedAt
);

public record CreateReviewRequest(int Rating, string? Comment);

public record PickupPointDto(int Id, string Address, string? WorkingHours, bool IsActive);
public record SavePickupPointRequest(string Address, string? WorkingHours, bool IsActive);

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

public record AddToCartRequest(int ProductId, int Quantity);
public record UpdateCartQuantityRequest(int Quantity);

public record CreateOrderRequest(
    string DeliveryType,
    string? DeliveryAddress,
    int? PickupPointId,
    int? SingleProductId,
    int? SingleProductQuantity
);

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

public record UpdateOrderStatusRequest(int StatusId);
public record OrderStatusDto(int Id, string Name);
