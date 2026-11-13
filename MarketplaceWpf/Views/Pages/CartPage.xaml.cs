using System.Windows;
using System.Windows.Controls;
using MarketplaceWpf.Models;
using MarketplaceWpf.Services;

namespace MarketplaceWpf.Views.Pages;

public partial class CartPage : Page
{
    private readonly ApiService _api = new();
    private List<CartItemDto> _items = new();

    public CartPage()
    {
        InitializeComponent();
        Loaded += CartPage_Loaded;
    }

    private async void CartPage_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var points = await _api.GetPickupPointsAsync(true);
            PickupComboBox.ItemsSource = points;
            if (points.Any()) PickupComboBox.SelectedIndex = 0;

            await LoadCartAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadCartAsync()
    {
        _items = await _api.GetCartAsync();
        CartList.ItemsSource = _items;

        decimal total = _items.Sum(i => i.TotalPrice);
        TotalAmountText.Text = $"Итого: {total:N2} ₽";

        if (total < 600)
        {
            PickupRadio.IsChecked = true;
            DeliveryRadio.IsEnabled = false;
        }
        else
        {
            DeliveryRadio.IsEnabled = true;
        }
    }

    private void DeliveryType_Changed(object sender, RoutedEventArgs e)
    {
        if (PickupPanel == null || AddressPanel == null) return;
        bool isPickup = PickupRadio.IsChecked == true;
        PickupPanel.Visibility = isPickup ? Visibility.Visible : Visibility.Collapsed;
        AddressPanel.Visibility = isPickup ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void IncreaseQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is CartItemDto item)
        {
            try
            {
                await _api.UpdateCartQuantityAsync(item.ProductId, item.Quantity + 1);
                await LoadCartAsync();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }

    private async void DecreaseQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is CartItemDto item)
        {
            try
            {
                await _api.UpdateCartQuantityAsync(item.ProductId, item.Quantity - 1);
                await LoadCartAsync();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }

    private async void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is CartItemDto item)
        {
            try
            {
                await _api.RemoveFromCartAsync(item.ProductId);
                await LoadCartAsync();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }

    private async void Checkout_Click(object sender, RoutedEventArgs e)
    {
        if (!_items.Any())
        {
            MessageBox.Show("Корзина пуста");
            return;
        }

        bool isPickup = PickupRadio.IsChecked == true;
        int? pickupId = isPickup ? (PickupComboBox.SelectedItem as PickupPointDto)?.Id : null;
        string? address = !isPickup ? AddressBox.Text.Trim() : null;

        try
        {
            var req = new CreateOrderRequest(isPickup ? "Pickup" : "Delivery", address, pickupId, null, null);
            var order = await _api.CreateOrderAsync(req);
            MessageBox.Show($"Заказ №{order.Id} успешно оформлен! Сумма: {order.TotalAmount:N2} ₽");
            await LoadCartAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка оформления", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
