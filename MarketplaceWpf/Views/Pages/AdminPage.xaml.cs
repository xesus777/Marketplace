using System.Windows;
using System.Windows.Controls;
using MarketplaceWpf.Models;
using MarketplaceWpf.Services;
using System.IO;
using Microsoft.Win32;


namespace MarketplaceWpf.Views.Pages;

public partial class AdminPage : Page
{
    private readonly ApiService _api = new();

    public AdminPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAllDataAsync();
    }

    private async Task LoadAllDataAsync()
    {
        try
        {
            var categories = await _api.GetCategoriesAsync();
            ProdCategoryCombo.ItemsSource = categories;
            AdminCategoriesListView.ItemsSource = categories;

            AdminProductsListView.ItemsSource = await _api.GetProductsAsync();
            AdminPickupListView.ItemsSource = await _api.GetPickupPointsAsync(false);
            AdminOrdersListView.ItemsSource = await _api.GetAllOrdersAsync();
            OrderStatusCombo.ItemsSource = await _api.GetStatusesAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void SwitchSection(Grid active)
    {
        ProductsSection.Visibility = Visibility.Collapsed;
        CategoriesSection.Visibility = Visibility.Collapsed;
        PickupSection.Visibility = Visibility.Collapsed;
        OrdersSection.Visibility = Visibility.Collapsed;
        active.Visibility = Visibility.Visible;
    }

    private void ShowProducts_Click(object sender, RoutedEventArgs e) => SwitchSection(ProductsSection);
    private void ShowCategories_Click(object sender, RoutedEventArgs e) => SwitchSection(CategoriesSection);
    private void ShowPickupPoints_Click(object sender, RoutedEventArgs e) => SwitchSection(PickupSection);
    private void ShowOrders_Click(object sender, RoutedEventArgs e) => SwitchSection(OrdersSection);

    private void AdminProductsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AdminProductsListView.SelectedItem is ProductResponse p)
        {
            ProdNameBox.Text = p.Name;
            ProdPriceBox.Text = p.Price.ToString();
            ProdStockBox.Text = p.StockQuantity.ToString();
            ProdPackBox.Text = p.PackQuantity?.ToString() ?? "";
            ProdImageBox.Text = p.ImagePath ?? "";
            ProdDescBox.Text = p.Description ?? "";
            ProdAvailableCheck.IsChecked = p.IsAvailable;
            ProdCategoryCombo.SelectedItem = (ProdCategoryCombo.ItemsSource as List<CategoryDto>)?.FirstOrDefault(c => c.Id == p.CategoryId);
        }
    }

    private SaveProductRequest ReadProductForm()
    {
        if (!decimal.TryParse(ProdPriceBox.Text, out decimal price)) throw new Exception("Некорректная цена");
        if (!int.TryParse(ProdStockBox.Text, out int stock)) throw new Exception("Некорректный остаток");
        int? pack = int.TryParse(ProdPackBox.Text, out int pVal) ? pVal : null;
        int catId = (ProdCategoryCombo.SelectedItem as CategoryDto)?.Id ?? throw new Exception("Выберите категорию");

        return new SaveProductRequest(
            ProdNameBox.Text.Trim(),
            price,
            ProdDescBox.Text.Trim(),
            catId,
            string.IsNullOrWhiteSpace(ProdImageBox.Text) ? null : ProdImageBox.Text.Trim(),
            stock,
            pack,
            ProdAvailableCheck.IsChecked == true
        );
    }

    private async void CreateProduct_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _api.CreateProductAsync(ReadProductForm());
            await LoadAllDataAsync();
            MessageBox.Show("Товар добавлен!");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void UpdateProduct_Click(object sender, RoutedEventArgs e)
    {
        if (AdminProductsListView.SelectedItem is not ProductResponse selected) return;
        try
        {
            await _api.UpdateProductAsync(selected.Id, ReadProductForm());
            await LoadAllDataAsync();
            MessageBox.Show("Товар обновлён!");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void AdminCategoriesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AdminCategoriesListView.SelectedItem is CategoryDto c)
            CatNameBox.Text = c.Name;
    }

    private async void CreateCategory_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _api.CreateCategoryAsync(CatNameBox.Text.Trim());
            CatNameBox.Clear();
            await LoadAllDataAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void UpdateCategory_Click(object sender, RoutedEventArgs e)
    {
        if (AdminCategoriesListView.SelectedItem is not CategoryDto selected) return;
        try
        {
            await _api.UpdateCategoryAsync(selected.Id, CatNameBox.Text.Trim());
            await LoadAllDataAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void AdminPickupListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AdminPickupListView.SelectedItem is PickupPointDto pp)
        {
            PpAddressBox.Text = pp.Address;
            PpHoursBox.Text = pp.WorkingHours ?? "";
            PpActiveCheck.IsChecked = pp.IsActive;
        }
    }

    private async void CreatePp_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _api.CreatePickupPointAsync(new SavePickupPointRequest(PpAddressBox.Text.Trim(), PpHoursBox.Text.Trim(), PpActiveCheck.IsChecked == true));
            await LoadAllDataAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void UpdatePp_Click(object sender, RoutedEventArgs e)
    {
        if (AdminPickupListView.SelectedItem is not PickupPointDto selected) return;
        try
        {
            await _api.UpdatePickupPointAsync(selected.Id, new SavePickupPointRequest(PpAddressBox.Text.Trim(), PpHoursBox.Text.Trim(), PpActiveCheck.IsChecked == true));
            await LoadAllDataAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void ChangeOrderStatus_Click(object sender, RoutedEventArgs e)
    {
        if (AdminOrdersListView.SelectedItem is not OrderResponse order || OrderStatusCombo.SelectedItem is not OrderStatusDto status)
        {
            MessageBox.Show("Выберите заказ и новый статус");
            return;
        }

        try
        {
            await _api.UpdateOrderStatusAsync(order.Id, status.Id);
            await LoadAllDataAsync();
            MessageBox.Show("Статус заказа обновлён!");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void SelectImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение товара",
            Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                Directory.CreateDirectory(imagesDir);

                string fileName = Path.GetFileName(dialog.FileName);
                string destPath = Path.Combine(imagesDir, fileName);

                File.Copy(dialog.FileName, destPath, overwrite: true);

                string projectImagesDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\Images"));
                if (Directory.Exists(projectImagesDir))
                {
                    File.Copy(dialog.FileName, Path.Combine(projectImagesDir, fileName), overwrite: true);
                }

                ProdImageBox.Text = fileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось скопировать фото: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

}
