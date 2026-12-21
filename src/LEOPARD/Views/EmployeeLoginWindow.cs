using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class EmployeeLoginWindow : Window
{
    private readonly EmployeeAccountService _accounts = new();
    private readonly TextBox _username = new() { PlaceholderText = "Логін", Text = "" };
    private readonly TextBox _displayName = new() { PlaceholderText = "Ім’я працівника", Text = "" };
    private readonly TextBox _password = new() { PlaceholderText = "Пароль", PasswordChar = '●' };
    private readonly ComboBox _role = new() { ItemsSource = new[] { "Власник", "Адміністратор", "Оператор" }, SelectedIndex = 0 };
    private readonly TextBlock _error = new() { Foreground = Brush("#E08B62"), TextWrapping = TextWrapping.Wrap };
    private readonly Button _submit = new() { Content = "Увійти", HorizontalAlignment = HorizontalAlignment.Stretch, Background = Brush("#D6EF55"), Foreground = Brush("#1C2408"), FontWeight = FontWeight.Bold, Padding = new Thickness(14, 11) };

    public EmployeeAccount? SignedInAccount { get; private set; }

    public EmployeeLoginWindow()
    {
        Title = "LEOPARD — Вхід працівника"; Width = 460; Height = 570; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        _submit.Click += (_, _) => Submit();
        _password.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Submit(); };

        var form = new StackPanel { Spacing = 12, Margin = new Thickness(28, 31), VerticalAlignment = VerticalAlignment.Center };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 11, Margin = new Thickness(0, 0, 0, 12) };
        brand.Children.Add(new Border { Width = 39, Height = 39, CornerRadius = new CornerRadius(12), Background = Brush("#D6EF55"), Child = new TextBlock { Text = "L", Foreground = Brush("#1C2408"), FontSize = 24, FontWeight = FontWeight.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var brandText = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        brandText.Children.Add(new TextBlock { Text = "LEOPARD", FontSize = 16, FontWeight = FontWeight.Black, LetterSpacing = 0.7 });
        brandText.Children.Add(new TextBlock { Text = "CLUB CONTROL", FontSize = 9, Foreground = Brush("#A39888"), LetterSpacing = 1 });
        brand.Children.Add(brandText); form.Children.Add(brand);
        form.Children.Add(new TextBlock { Text = _accounts.NeedsSetup ? "Запусти свій клуб" : "Раді бачити знову", FontSize = 27, FontWeight = FontWeight.Bold });
        form.Children.Add(new TextBlock { Text = _accounts.NeedsSetup ? "Створи обліковий запис власника, щоб почати." : "Увійди, щоб відкрити робочий простір клубу.", Foreground = Brush("#A39888"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -5, 0, 7) });
        AddField(form, "ЛОГІН", _username);
        AddField(form, "ІМ’Я ПРАЦІВНИКА", _displayName);
        AddField(form, "РОЛЬ", _role);
        AddField(form, "ПАРОЛЬ", _password);
        form.Children.Add(_error);
        _submit.Margin = new Thickness(0, 8, 0, 0); form.Children.Add(_submit);
        form.Children.Add(new TextBlock { Text = "Захищений вхід · LEOPARD club management", Foreground = Brush("#667185"), FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) });
        Content = new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18), Margin = new Thickness(24), Child = form };
        UpdateMode();
    }

    private static void AddField(Panel panel, string label, Control input)
    {
        var field = new StackPanel { Spacing = 5 };
        field.Children.Add(new TextBlock { Text = label, Foreground = Brush("#A39888"), FontSize = 9, FontWeight = FontWeight.SemiBold, LetterSpacing = 0.5 });
        field.Children.Add(input); panel.Children.Add(field);
    }

    private void UpdateMode()
    {
        var setup = _accounts.NeedsSetup;
        _displayName.IsVisible = setup; _role.IsVisible = setup;
        if (_displayName.Parent is Control displayField) displayField.IsVisible = setup;
        if (_role.Parent is Control roleField) roleField.IsVisible = setup;
        _submit.Content = setup ? "Створити власника й увійти" : "Увійти  →";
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

    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

