using MarketplaceWpf.Services;
using MarketplaceWpf.Views;
using MarketplaceWpf.Views.Pages;
using System.Windows;

namespace MarketplaceWpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        UpdateHeader();
        MainFrame.Navigate(new CatalogPage());
    }

    public void UpdateHeader()
    {
        bool auth = ApiService.IsAuthorized;
        bool admin = ApiService.IsAdmin;

        UserInfoText.Text = auth ? $"{ApiService.CurrentLogin} ({ApiService.CurrentRole})" : "Гость";
        AuthBtn.Content = auth ? "Выйти" : "Войти";

        FavoritesBtn.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        CartBtn.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        OrdersBtn.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        AdminBtn.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Catalog_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CatalogPage());
    private void Favorites_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new FavoritesPage());
    private void Cart_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CartPage());
    private void Orders_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new OrdersPage());
    private void Admin_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new AdminPage());

    private void Auth_Click(object sender, RoutedEventArgs e)
    {
        if (ApiService.IsAuthorized)
        {
            ApiService.Logout();
            UpdateHeader();
            MainFrame.Navigate(new CatalogPage());
        }
        else
        {
            MainFrame.Navigate(new AuthPage());
        }
    }
}
