using System.Windows;
using System.Windows.Controls;
using MarketplaceWpf.Models;
using MarketplaceWpf.Services;

namespace MarketplaceWpf.Views.Pages;

public partial class FavoritesPage : Page
{
    private readonly ApiService _api = new();

    public FavoritesPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadFavoritesAsync();
    }

    private async Task LoadFavoritesAsync()
    {
        try
        {
            FavoritesList.ItemsSource = await _api.GetFavoritesAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void MoveToCart_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ProductResponse product)
        {
            try
            {
                await _api.MoveFromFavoriteToCartAsync(product.Id);
                await LoadFavoritesAsync();
                MessageBox.Show("Товар перенесён в корзину!");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ProductResponse product)
        {
            try
            {
                await _api.RemoveFromFavoritesAsync(product.Id);
                await LoadFavoritesAsync();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
}
