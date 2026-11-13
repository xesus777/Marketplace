using MarketplaceApi.Data;
using MarketplaceApi.DTO;
using MarketplaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceApi.Services;

public class ReviewAndFavoriteService
{
    private readonly MarketplaceDbContext _context;

    public ReviewAndFavoriteService(MarketplaceDbContext context)
    {
        _context = context;
    }

    public async Task<List<ReviewResponse>> GetProductReviewsAsync(int productId)
    {
        return await _context.Reviews
            .Include(r => r.User)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewResponse(
                r.Id,
                r.UserId,
                r.User.Login,
                r.Rating,
                r.Comment,
                r.CreatedAt
            ))
            .ToListAsync();
    }

    public async Task AddOrUpdateReviewAsync(int userId, int productId, CreateReviewRequest req)
    {
        if (req.Rating < 1 || req.Rating > 5)
            throw new Exception("Оценка должна быть от 1 до 5");

        var existing = await _context.Reviews
            .FirstOrDefaultAsync(r => r.UserId == userId && r.ProductId == productId);

        if (existing != null)
        {
            existing.Rating = req.Rating;
            existing.Comment = req.Comment;
            existing.CreatedAt = DateTime.UtcNow;
        }
        else
        {
            _context.Reviews.Add(new Review
            {
                UserId = userId,
                ProductId = productId,
                Rating = req.Rating,
                Comment = req.Comment,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteReviewAsync(int reviewId)
    {
        var review = await _context.Reviews.FindAsync(reviewId)
            ?? throw new Exception("Отзыв не найден");
        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();
    }

    public async Task<List<ProductResponse>> GetFavoritesAsync(int userId)
    {
        var favProducts = await _context.Favorites
            .Include(f => f.Product).ThenInclude(p => p.Category)
            .Include(f => f.Product).ThenInclude(p => p.Reviews)
            .Where(f => f.UserId == userId)
            .Select(f => f.Product)
            .ToListAsync();

        return favProducts.Select(p => new ProductResponse(
            p.Id,
            p.Name,
            p.Price,
            p.Description,
            p.CategoryId,
            p.Category.Name,
            p.ImagePath,
            p.Reviews.Any() ? Math.Round(p.Reviews.Average(r => r.Rating), 1) : 0.0,
            p.Reviews.Count,
            p.StockQuantity,
            p.PackQuantity,
            p.IsAvailable
        )).ToList();
    }

    public async Task AddToFavoritesAsync(int userId, int productId)
    {
        bool exists = await _context.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId);
        if (!exists)
        {
            _context.Favorites.Add(new Favorite { UserId = userId, ProductId = productId });
            await _context.SaveChangesAsync();
        }
    }

    public async Task RemoveFromFavoritesAsync(int userId, int productId)
    {
        var fav = await _context.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);
        if (fav != null)
        {
            _context.Favorites.Remove(fav);
            await _context.SaveChangesAsync();
        }
    }
}
