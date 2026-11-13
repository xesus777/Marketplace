using System.Windows;
using System.Windows.Controls;
using MarketplaceWpf.Models;
using MarketplaceWpf.Services;

namespace MarketplaceWpf.Views.Pages;

public partial class OrdersPage : Page
{
    private readonly ApiService _api = new();

    public OrdersPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        if (SortComboBox == null || OrdersListView == null) return;
        bool newestFirst = SortComboBox.SelectedIndex == 0;

        try
        {
            var orders = await _api.GetMyOrdersAsync(newestFirst);
            OrdersListView.ItemsSource = orders.Select(o => new OrderViewItem(o)).ToList();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => await LoadOrdersAsync();

    private class OrderViewItem
    {
        public int Id { get; }
        public DateTime CreatedAt { get; }
        public string StatusName { get; }
        public decimal TotalAmount { get; }
        public string DeliveryInfo { get; }
        public List<OrderItemResponse> Items { get; }

        public OrderViewItem(OrderResponse o)
        {
            Id = o.Id;
            CreatedAt = o.CreatedAt;
            StatusName = o.StatusName;
            TotalAmount = o.TotalAmount;
            Items = o.Items;
            DeliveryInfo = o.DeliveryType == "Pickup"
                ? $"Самовывоз из ПВЗ: {o.PickupPointAddress}"
                : $"Доставка по адресу: {o.DeliveryAddress}";
        }
    }
}
