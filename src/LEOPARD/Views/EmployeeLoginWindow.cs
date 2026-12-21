using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class EmployeeLoginWindow : Window
{
    private readonly EmployeeAccountService _accounts = new();
    private readonly TextBox _username = new() { PlaceholderText = "Логін", Text = "" };
    private readonly TextBox _displayName = new() { PlaceholderText = "Ім’я працівника", Text = "" };
    private readonly TextBox _password = new() { PlaceholderText = "Пароль", PasswordChar = '●' };
    private readonly ComboBox _role = new() { ItemsSource = new[] { "Власник", "Адміністратор", "Оператор" }, SelectedIndex = 0 };
    private readonly TextBlock _error = new() { Foreground = Brush("#FF8A80"), TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly Button _submit = new() { Content = "Увійти", HorizontalAlignment = HorizontalAlignment.Stretch };

    public EmployeeAccount? SignedInAccount { get; private set; }

    public EmployeeLoginWindow()
    {
        Title = "LEOPARD — Вхід працівника"; Width = 410; Height = 430; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Brush("#0B0E13"); Foreground = Brush("#F2F4F7");
        _submit.Click += (_, _) => Submit();
        _password.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Submit(); };
        var form = new StackPanel { Spacing = 11, Margin = new Thickness(26), VerticalAlignment = VerticalAlignment.Center };
        form.Children.Add(new TextBlock { Text = "LEOPARD", FontSize = 13, FontWeight = Avalonia.Media.FontWeight.Bold, Foreground = Brush("#C7F36B") });
        form.Children.Add(new TextBlock { Text = _accounts.NeedsSetup ? "Створення власника клубу" : "Вхід працівника", FontSize = 23, FontWeight = Avalonia.Media.FontWeight.Bold });
        form.Children.Add(new TextBlock { Text = "Увійдіть, щоб відкрити робочий простір клубу.", Foreground = Brush("#9BA7B7"), FontSize = 12 });
        form.Children.Add(_username); form.Children.Add(_displayName); form.Children.Add(_role); form.Children.Add(_password); form.Children.Add(_error); form.Children.Add(_submit);
        Content = new Border { Background = Brush("#151A22"), BorderBrush = Brush("#242B36"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Margin = new Thickness(18), Child = form };
        UpdateMode();
    }

    private void UpdateMode()
    {
        var setup = _accounts.NeedsSetup;
        _displayName.IsVisible = setup; _role.IsVisible = setup;
        _submit.Content = setup ? "Створити власника й увійти" : "Увійти";
    }

    private void Submit()
    {
        _error.Text = "";
        if (_accounts.NeedsSetup)
        {
            if (!_accounts.Add(_username.Text ?? "", _displayName.Text ?? "", _password.Text ?? "", "Власник", out var error)) { _error.Text = error; return; }
            SignedInAccount = _accounts.Authenticate(_username.Text ?? "", _password.Text ?? "");
        }
        else SignedInAccount = _accounts.Authenticate(_username.Text ?? "", _password.Text ?? "");
        if (SignedInAccount is null) { _error.Text = "Неправильний логін або пароль."; return; }
        Close();
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}
