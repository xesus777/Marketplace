using System.IO;
using System.Windows;
using System.Windows.Controls;
using MarketplaceWpf.Models;
using MarketplaceWpf.Services;

namespace MarketplaceWpf.Views.Pages;

public partial class CatalogPage : Page
{
    private readonly ApiService _api = new();

    public CatalogPage()
    {
        InitializeComponent();
        Loaded += CatalogPage_Loaded;
    }

    private async void CatalogPage_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var categories = await _api.GetCategoriesAsync();
            categories.Insert(0, new CategoryDto(0, "Все категории"));
            CategoryComboBox.ItemsSource = categories;
            CategoryComboBox.SelectedIndex = 0;

            await LoadProductsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка загрузки каталога", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadProductsAsync()
    {
        string? search = string.IsNullOrWhiteSpace(SearchBox.Text) ? null : SearchBox.Text.Trim();
        int? catId = (CategoryComboBox.SelectedItem as CategoryDto)?.Id;
        decimal? minPrice = decimal.TryParse(MinPriceBox.Text, out var min) ? min : null;
        decimal? maxPrice = decimal.TryParse(MaxPriceBox.Text, out var max) ? max : null;

        var products = await _api.GetProductsAsync(search, catId, minPrice, maxPrice);

        ProductsList.ItemsSource = products.Select(p => new ProductCardItem(p)).ToList();
    }

    private async void Filter_Click(object sender, RoutedEventArgs e) => await LoadProductsAsync();

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Clear();
        MinPriceBox.Clear();
        MaxPriceBox.Clear();
        CategoryComboBox.SelectedIndex = 0;
        await LoadProductsAsync();
    }

    private void OpenProduct_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ProductResponse product)
        {
            if (Window.GetWindow(this) is MainWindow main)
                main.MainFrame.Navigate(new ProductPage(product));
        }
    }

    private class ProductCardItem
    {
        public ProductResponse Product { get; }
        public string Name => Product.Name;
        public string CategoryName => Product.CategoryName;
        public decimal Price => Product.Price;
        public double AverageRating => Product.AverageRating;
        public string AvailabilityText => (!Product.IsAvailable || Product.StockQuantity <= 0)
            ? "Нет в наличии"
            : $"В наличии: {Product.StockQuantity} шт.";

        public string? FullImageUri
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Product.ImagePath)) return null;
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Product.ImagePath);
                return File.Exists(fullPath) ? fullPath : $"pack://application:,,,/Images/{Product.ImagePath}";
            }
        }

        public ProductCardItem(ProductResponse product) => Product = product;
    }
}
