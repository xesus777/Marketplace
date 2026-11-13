using MarketplaceWpf.Models;
using MarketplaceWpf.Services;
using MarketplaceWpf.Views.Pages;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace MarketplaceWpf.Views.Pages;

public partial class ProductPage : Page
{
    private readonly ApiService _api = new();
    private readonly ProductResponse _product;

    public ProductPage(ProductResponse product)
    {
        InitializeComponent();
        _product = product;
        Loaded += ProductPage_Loaded;
    }

    private async void ProductPage_Loaded(object sender, RoutedEventArgs e)
    {
        NameText.Text = _product.Name;
        CategoryText.Text = $"Категория: {_product.CategoryName}";
        PriceText.Text = $"{_product.Price:N2} ₽";
        RatingText.Text = $"Средняя оценка: {_product.AverageRating} ★ (отзывов: {_product.ReviewsCount})";
        StockText.Text = $"На складе: {_product.StockQuantity} шт.";
        PackText.Text = _product.PackQuantity.HasValue ? $"В упаковке: {_product.PackQuantity} шт." : "";
        DescriptionText.Text = string.IsNullOrWhiteSpace(_product.Description) ? "Описание отсутствует" : _product.Description;

        LoadProductImage(_product.ImagePath);

        if (!_product.IsAvailable || _product.StockQuantity <= 0)
        {
            BuyPanel.Visibility = Visibility.Collapsed;
            UnavailableText.Visibility = Visibility.Visible;
        }

        AddReviewPanel.Visibility = ApiService.IsAuthorized ? Visibility.Visible : Visibility.Collapsed;

        await LoadReviewsAndPickupPointsAsync();
    }

    private void LoadProductImage(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return;
        try
        {
            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", imagePath);
            if (File.Exists(fullPath))
                ProductImage.Source = new BitmapImage(new Uri(fullPath));
            else
                ProductImage.Source = new BitmapImage(new Uri($"pack://application:,,,/Images/{imagePath}"));
        }
        catch { }
    }

    private async Task LoadReviewsAndPickupPointsAsync()
    {
        try
        {
            ReviewsList.ItemsSource = await _api.GetReviewsAsync(_product.Id);
            var points = await _api.GetPickupPointsAsync(true);
            PickupComboBox.ItemsSource = points;
            if (points.Any()) PickupComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow main)
            main.MainFrame.Navigate(new CatalogPage());
    }

    private void DeliveryType_Changed(object sender, RoutedEventArgs e)
    {
        if (PickupComboBox == null || AddressBox == null) return;
        bool isPickup = PickupRadio.IsChecked == true;
        PickupComboBox.Visibility = isPickup ? Visibility.Visible : Visibility.Collapsed;
        AddressBox.Visibility = isPickup ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void AddToCart_Click(object sender, RoutedEventArgs e)
    {
        if (!ApiService.IsAuthorized)
        {
            MessageBox.Show("Войдите в аккаунт, чтобы добавлять товары в корзину");
            return;
        }

        if (!int.TryParse(QuantityBox.Text, out int qty) || qty <= 0)
        {
            MessageBox.Show("Укажите корректное количество");
            return;
        }

        try
        {
            await _api.AddToCartAsync(_product.Id, qty);
            MessageBox.Show("Товар добавлен в корзину!");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void AddToFavorites_Click(object sender, RoutedEventArgs e)
    {
        if (!ApiService.IsAuthorized)
        {
            MessageBox.Show("Войдите в аккаунт, чтобы добавить товар в избранное");
            return;
        }

        try
        {
            await _api.AddToFavoritesAsync(_product.Id);
            MessageBox.Show("Товар добавлен в избранное!");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void BuyNow_Click(object sender, RoutedEventArgs e)
    {
        if (!ApiService.IsAuthorized)
        {
            MessageBox.Show("Войдите в аккаунт для оформления покупки");
            return;
        }

        if (!int.TryParse(QuantityBox.Text, out int qty) || qty <= 0)
        {
            MessageBox.Show("Укажите корректное количество");
            return;
        }

        bool isPickup = PickupRadio.IsChecked == true;
        int? pickupId = isPickup ? (PickupComboBox.SelectedItem as PickupPointDto)?.Id : null;
        string? address = !isPickup ? AddressBox.Text.Trim() : null;

        try
        {
            var req = new CreateOrderRequest(isPickup ? "Pickup" : "Delivery", address, pickupId, _product.Id, qty);
            var order = await _api.CreateOrderAsync(req);
            MessageBox.Show($"Заказ №{order.Id} оформлен! Итоговая сумма: {order.TotalAmount:N2} ₽");
            if (Window.GetWindow(this) is MainWindow main)
                main.MainFrame.Navigate(new CatalogPage());
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка оформления", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void SendReview_Click(object sender, RoutedEventArgs e)
    {
        int rating = int.Parse(((ComboBoxItem)RatingComboBox.SelectedItem).Content.ToString()!);
        try
        {
            await _api.AddReviewAsync(_product.Id, rating, CommentBox.Text.Trim());
            CommentBox.Clear();
            await LoadReviewsAndPickupPointsAsync();
            MessageBox.Show("Отзыв сохранён!");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
