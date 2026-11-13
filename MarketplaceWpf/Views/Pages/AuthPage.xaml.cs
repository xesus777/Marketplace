using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MarketplaceWpf.Services;

namespace MarketplaceWpf.Views.Pages;

public partial class AuthPage : Page
{
    private readonly ApiService _api = new();
    private bool _isRegisterMode = false;

    public AuthPage()
    {
        InitializeComponent();
    }

    private void SwitchMode_Click(object sender, MouseButtonEventArgs e)
    {
        _isRegisterMode = !_isRegisterMode;

        if (_isRegisterMode)
        {
            TitleText.Text = "Создать аккаунт";
            SubtitleText.Text = "Заполните данные для регистрации";
            ConfirmPanel.Visibility = Visibility.Visible;
            ActionButton.Content = "Зарегистрироваться";
            SwitchPromptText.Text = "Уже есть аккаунт? ";
            SwitchLinkText.Text = "Войти";
        }
        else
        {
            TitleText.Text = "Вход в аккаунт";
            SubtitleText.Text = "Введите логин и пароль для продолжения";
            ConfirmPanel.Visibility = Visibility.Collapsed;
            ActionButton.Content = "Войти";
            SwitchPromptText.Text = "Нет аккаунта? ";
            SwitchLinkText.Text = "Зарегистрироваться";
        }
    }

    private async void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        string login = LoginBox.Text.Trim();
        string password = PasswordBox.Password;

        try
        {
            if (_isRegisterMode)
            {
                await _api.RegisterAsync(login, password, ConfirmPasswordBox.Password);
                MessageBox.Show("Регистрация прошла успешно!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                await _api.LoginAsync(login, password);
            }

            if (Window.GetWindow(this) is MainWindow main)
            {
                main.UpdateHeader();
                main.MainFrame.Navigate(new CatalogPage());
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
