using MarketplaceApi.Data;
using MarketplaceApi.DTO;
using MarketplaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceApi.Services;

public class ProductService
{
    private readonly MarketplaceDbContext _context;

    public ProductService(MarketplaceDbContext context)
    {
        _context = context;
    }

    public async Task<List<ProductResponse>> GetProductsAsync(
        string? search,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .Include(p => p.Reviews)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));

        if (categoryId.HasValue && categoryId.Value > 0)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);

        var products = await query.ToListAsync();
        return products.Select(MapToResponse).ToList();
    }

    public async Task<ProductResponse?> GetByIdAsync(int id)
    {
        var product = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Reviews)
            .FirstOrDefaultAsync(p => p.Id == id);

        return product == null ? null : MapToResponse(product);
    }

    public async Task<ProductResponse> CreateProductAsync(SaveProductRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) throw new Exception("Введите название товара");
        if (req.Price < 0) throw new Exception("Цена не может быть отрицательной");
        if (req.StockQuantity < 0) throw new Exception("Остаток не может быть отрицательным");

        var product = new Product
        {
            Name = req.Name,
            Price = req.Price,
            Description = req.Description,
            CategoryId = req.CategoryId,
            ImagePath = req.ImagePath,
            StockQuantity = req.StockQuantity,
            PackQuantity = req.PackQuantity,
            IsAvailable = req.IsAvailable
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(product.Id))!;
    }

    public async Task<ProductResponse> UpdateProductAsync(int id, SaveProductRequest req)
    {
        var product = await _context.Products.FindAsync(id)
            ?? throw new Exception("Товар не найден");

        product.Name = req.Name;
        product.Price = req.Price;
        product.Description = req.Description;
        product.CategoryId = req.CategoryId;
        product.ImagePath = req.ImagePath;
        product.StockQuantity = req.StockQuantity;
        product.PackQuantity = req.PackQuantity;
        product.IsAvailable = req.IsAvailable;

        await _context.SaveChangesAsync();
        return (await GetByIdAsync(product.Id))!;
    }

    public async Task<List<CategoryDto>> GetCategoriesAsync()
    {
        return await _context.Categories
            .Select(c => new CategoryDto(c.Id, c.Name))
            .ToListAsync();
    }

    public async Task<CategoryDto> CreateCategoryAsync(SaveCategoryRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) throw new Exception("Введите название категории");
        var category = new Category { Name = req.Name };
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        return new CategoryDto(category.Id, category.Name);
    }

    public async Task UpdateCategoryAsync(int id, SaveCategoryRequest req)
    {
        var category = await _context.Categories.FindAsync(id)
            ?? throw new Exception("Категория не найдена");
        category.Name = req.Name;
        await _context.SaveChangesAsync();
    }

    private static ProductResponse MapToResponse(Product p)
    {
        double avgRating = p.Reviews.Any()
            ? Math.Round(p.Reviews.Average(r => r.Rating), 1)
            : 0.0;

        return new ProductResponse(
            p.Id,
            p.Name,
            p.Price,
            p.Description,
            p.CategoryId,
            p.Category.Name,
            p.ImagePath,
            avgRating,
            p.Reviews.Count,
            p.StockQuantity,
            p.PackQuantity,
            p.IsAvailable
        );
    }
}
