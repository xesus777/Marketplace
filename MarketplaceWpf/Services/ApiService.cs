using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MarketplaceWpf.Models;

namespace MarketplaceWpf.Services;

public class ApiService
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static string? Token { get; private set; }
    public static string CurrentLogin { get; private set; } = "Гость";
    public static string CurrentRole { get; private set; } = "Guest";

    public static bool IsAuthorized => !string.IsNullOrEmpty(Token);
    public static bool IsAdmin => CurrentRole == "Admin";

    public ApiService()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };

        _client = new HttpClient(handler)
        {

            BaseAddress = new Uri("https://localhost:7215")

        };
    }

    public static void Logout()
    {
        Token = null;
        CurrentLogin = "Гость";
        CurrentRole = "Guest";
    }

    private void SetAuthHeader()
    {
        if (IsAuthorized)
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        else
            _client.DefaultRequestHeaders.Authorization = null;
    }

    private static async Task CheckErrorAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out var err))
                    throw new Exception(err.GetString());
            }
            catch (JsonException) { }
            throw new Exception($"Ошибка: {response.StatusCode}");
        }
    }

    public async Task LoginAsync(string login, string password)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/login", new UserLoginRequest(login, password));
        await CheckErrorAsync(res);
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions);
        Token = auth!.Token;
        CurrentLogin = auth.Login;
        CurrentRole = auth.Role;
    }

    public async Task RegisterAsync(string login, string password, string confirmPassword)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", new UserRegisterRequest(login, password, confirmPassword));
        await CheckErrorAsync(res);
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions);
        Token = auth!.Token;
        CurrentLogin = auth.Login;
        CurrentRole = auth.Role;
    }

    public async Task<List<ProductResponse>> GetProductsAsync(string? search = null, int? categoryId = null, decimal? minPrice = null, decimal? maxPrice = null)
    {
        var list = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) list.Add($"search={Uri.EscapeDataString(search)}");
        if (categoryId.HasValue && categoryId > 0) list.Add($"categoryId={categoryId}");
        if (minPrice.HasValue) list.Add($"minPrice={minPrice}");
        if (maxPrice.HasValue) list.Add($"maxPrice={maxPrice}");

        string url = "/api/products" + (list.Any() ? "?" + string.Join("&", list) : "");
        return await _client.GetFromJsonAsync<List<ProductResponse>>(url, _jsonOptions) ?? new();
    }

    public async Task<List<CategoryDto>> GetCategoriesAsync() =>
        await _client.GetFromJsonAsync<List<CategoryDto>>("/api/products/categories", _jsonOptions) ?? new();

    public async Task CreateProductAsync(SaveProductRequest req)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsJsonAsync("/api/products", req));
    }

    public async Task UpdateProductAsync(int id, SaveProductRequest req)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PutAsJsonAsync($"/api/products/{id}", req));
    }

    public async Task CreateCategoryAsync(string name)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsJsonAsync("/api/products/categories", new SaveCategoryRequest(name)));
    }

    public async Task UpdateCategoryAsync(int id, string name)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PutAsJsonAsync($"/api/products/categories/{id}", new SaveCategoryRequest(name)));
    }

    public async Task<List<ReviewResponse>> GetReviewsAsync(int productId) =>
        await _client.GetFromJsonAsync<List<ReviewResponse>>($"/api/products/{productId}/reviews", _jsonOptions) ?? new();

    public async Task AddReviewAsync(int productId, int rating, string? comment)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsJsonAsync($"/api/products/{productId}/reviews", new CreateReviewRequest(rating, comment)));
    }

    public async Task DeleteReviewAsync(int reviewId)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.DeleteAsync($"/api/products/reviews/{reviewId}"));
    }

    public async Task<List<ProductResponse>> GetFavoritesAsync()
    {
        SetAuthHeader();
        return await _client.GetFromJsonAsync<List<ProductResponse>>("/api/favorites", _jsonOptions) ?? new();
    }

    public async Task AddToFavoritesAsync(int productId)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsync($"/api/favorites/{productId}", null));
    }

    public async Task RemoveFromFavoritesAsync(int productId)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.DeleteAsync($"/api/favorites/{productId}"));
    }

    public async Task<List<CartItemDto>> GetCartAsync()
    {
        SetAuthHeader();
        return await _client.GetFromJsonAsync<List<CartItemDto>>("/api/orders/cart", _jsonOptions) ?? new();
    }

    public async Task AddToCartAsync(int productId, int quantity = 1)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsJsonAsync("/api/orders/cart", new AddToCartRequest(productId, quantity)));
    }

    public async Task UpdateCartQuantityAsync(int productId, int quantity)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PutAsJsonAsync($"/api/orders/cart/{productId}", new UpdateCartQuantityRequest(quantity)));
    }

    public async Task RemoveFromCartAsync(int productId)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.DeleteAsync($"/api/orders/cart/{productId}"));
    }

    public async Task MoveFromFavoriteToCartAsync(int productId)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsync($"/api/orders/cart/from-favorite/{productId}", null));
    }

    public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest req)
    {
        SetAuthHeader();
        var res = await _client.PostAsJsonAsync("/api/orders", req);
        await CheckErrorAsync(res);
        return (await res.Content.ReadFromJsonAsync<OrderResponse>(_jsonOptions))!;
    }

    public async Task<List<OrderResponse>> GetMyOrdersAsync(bool newestFirst = true)
    {
        SetAuthHeader();
        return await _client.GetFromJsonAsync<List<OrderResponse>>($"/api/orders/my?newestFirst={newestFirst}", _jsonOptions) ?? new();
    }

    public async Task<List<OrderResponse>> GetAllOrdersAsync()
    {
        SetAuthHeader();
        return await _client.GetFromJsonAsync<List<OrderResponse>>("/api/orders/all", _jsonOptions) ?? new();
    }

    public async Task UpdateOrderStatusAsync(int orderId, int statusId)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PutAsJsonAsync($"/api/orders/{orderId}/status", new UpdateOrderStatusRequest(statusId)));
    }

    public async Task<List<OrderStatusDto>> GetStatusesAsync() =>
        await _client.GetFromJsonAsync<List<OrderStatusDto>>("/api/orders/statuses", _jsonOptions) ?? new();

    public async Task<List<PickupPointDto>> GetPickupPointsAsync(bool onlyActive = true) =>
        await _client.GetFromJsonAsync<List<PickupPointDto>>($"/api/orders/pickup-points?onlyActive={onlyActive}", _jsonOptions) ?? new();

    public async Task CreatePickupPointAsync(SavePickupPointRequest req)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PostAsJsonAsync("/api/orders/pickup-points", req));
    }

    public async Task UpdatePickupPointAsync(int id, SavePickupPointRequest req)
    {
        SetAuthHeader();
        await CheckErrorAsync(await _client.PutAsJsonAsync($"/api/orders/pickup-points/{id}", req));
    }
}

