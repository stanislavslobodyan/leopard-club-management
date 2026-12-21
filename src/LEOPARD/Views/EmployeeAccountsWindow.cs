using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class EmployeeAccountsWindow : Window
{
    private readonly EmployeeAccountService _service = new();
    private readonly EmployeeAccount _current;
    private readonly StackPanel _list = new() { Spacing = 7 };
    private readonly TextBox _username = new() { PlaceholderText = "Логін" };
    private readonly TextBox _name = new() { PlaceholderText = "Ім’я працівника" };
    private readonly TextBox _password = new() { PlaceholderText = "Пароль (від 8 символів)", PasswordChar = '●' };
    private readonly ComboBox _role = new() { ItemsSource = new[] { "Адміністратор", "Оператор" }, SelectedIndex = 1 };
    private readonly TextBlock _message = new() { Foreground = Brush("#FF8A80"), TextWrapping = Avalonia.Media.TextWrapping.Wrap };

    public EmployeeAccountsWindow(EmployeeAccount current)
    {
        _current = current;
        Title = "Працівники LEOPARD"; Width = 580; Height = 570; MinHeight = 400; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush("#0B0E13"); Foreground = Brush("#F2F4F7");
        if (current.Role == "Власник") _role.ItemsSource = new[] { "Адміністратор", "Оператор", "Власник" };
        var form = new StackPanel { Spacing = 9 };
        form.Children.Add(new TextBlock { Text = "Додати працівника", FontSize = 15, FontWeight = Avalonia.Media.FontWeight.Bold });
        form.Children.Add(_username); form.Children.Add(_name); form.Children.Add(_password); form.Children.Add(_role);
        var add = new Button { Content = "Додати обліковий запис", HorizontalAlignment = HorizontalAlignment.Left };
        add.Click += (_, _) => AddAccount(); form.Children.Add(add); form.Children.Add(_message);
        var layout = new StackPanel { Spacing = 14, Margin = new Thickness(18) };
        layout.Children.Add(new TextBlock { Text = "Облікові записи", FontSize = 22, FontWeight = Avalonia.Media.FontWeight.Bold });
        layout.Children.Add(new TextBlock { Text = "Паролі зберігаються у вигляді криптографічних хешів.", Foreground = Brush("#9BA7B7"), FontSize = 11 });
        layout.Children.Add(new Border { Background = Brush("#151A22"), BorderBrush = Brush("#242B36"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(12), Child = form });
        layout.Children.Add(new TextBlock { Text = "Працівники", FontSize = 14, FontWeight = Avalonia.Media.FontWeight.Bold });
        layout.Children.Add(new ScrollViewer { Content = _list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = layout; RefreshList();
    }

    private void AddAccount()
    {
        if (_role.SelectedItem?.ToString() == "Власник" && _current.Role != "Власник") { _message.Text = "Лише власник може створити іншого власника."; return; }
        if (!_service.Add(_username.Text ?? "", _name.Text ?? "", _password.Text ?? "", _role.SelectedItem?.ToString() ?? "", out var error)) { _message.Text = error; return; }
        AuditLogService.Record(_current.DisplayName, _current.Role, "Створення працівника", $"{_name.Text?.Trim()} · {_role.SelectedItem}");
        _username.Text = _name.Text = _password.Text = ""; _message.Text = "Обліковий запис створено."; _message.Foreground = Brush("#C7F36B"); RefreshList();
    }

    private void RefreshList()
    {
        _list.Children.Clear();
        foreach (var account in _service.Accounts)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Margin = new Thickness(0, 2) };
            row.Children.Add(new TextBlock { Text = $"{account.DisplayName} · {account.Username} · {account.Role}" + (account.IsActive ? "" : " · вимкнено"), VerticalAlignment = VerticalAlignment.Center });
            if (account.Username != _current.Username && (account.Role != "Власник" || _current.Role == "Власник"))
            {
                var toggle = new Button { Content = account.IsActive ? "Вимкнути" : "Увімкнути", Margin = new Thickness(8, 0) };
                toggle.Click += (_, _) =>
                {
                    if (_service.SetActive(account.Username, !account.IsActive))
                        AuditLogService.Record(_current.DisplayName, _current.Role, account.IsActive ? "Деактивація працівника" : "Активація працівника", $"{account.DisplayName} · {account.Username}");
                    RefreshList();
                };
                Grid.SetColumn(toggle, 1); row.Children.Add(toggle);
            }
            _list.Children.Add(new Border { Background = Brush("#11161E"), CornerRadius = new CornerRadius(6), Padding = new Thickness(9), Child = row });
        }
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}
