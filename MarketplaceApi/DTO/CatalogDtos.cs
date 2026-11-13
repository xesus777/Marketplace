namespace MarketplaceApi.DTO;


public record CategoryDto(
    int Id,
    string Name
);

public record SaveCategoryRequest(
    string Name
);

// товары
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

// отзывы
public record ReviewResponse(
    int Id,
    int UserId,
    string UserLogin,
    int Rating,
    string? Comment,
    DateTime CreatedAt
);

public record CreateReviewRequest(
    int Rating,
    string? Comment
);
