using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class EmployeeAccountsWindow : Window
{
    private readonly EmployeeAccountService _service = new();
    private readonly EmployeeAccount _current;
    private readonly StackPanel _list = new() { Spacing = 7 };
    private readonly TextBox _username = new() { PlaceholderText = "username" };
    private readonly TextBox _name = new() { PlaceholderText = "Ім’я працівника" };
    private readonly TextBox _password = new() { PlaceholderText = "Мінімум 8 символів", PasswordChar = '●' };
    private readonly ComboBox _role = new() { ItemsSource = new[] { "Адміністратор", "Оператор" }, SelectedIndex = 1 };
    private readonly TextBlock _message = new() { Foreground = Brush("#E08B62"), TextWrapping = TextWrapping.Wrap };

    public EmployeeAccountsWindow(EmployeeAccount current)
    {
        _current = current;
        Title = "LEOPARD — Працівники"; Width = 650; Height = 720; MinWidth = 460; MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        if (current.Role == "Власник") _role.ItemsSource = new[] { "Адміністратор", "Оператор", "Власник" };

        var layout = new StackPanel { Spacing = 15, Margin = new Thickness(22) };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        header.Children.Add(new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(14), Background = Brush("#272318"), Child = new TextBlock { Text = "♙", Foreground = Brush("#D6EF55"), FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var heading = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        heading.Children.Add(new TextBlock { Text = "Команда LEOPARD", FontSize = 22, FontWeight = FontWeight.Bold });
        heading.Children.Add(new TextBlock { Text = "КЕРУВАННЯ ДОСТУПОМ · паролі зберігаються у вигляді криптографічних хешів", FontSize = 9, Foreground = Brush("#A39888"), TextWrapping = TextWrapping.Wrap });
        header.Children.Add(heading); layout.Children.Add(header);

        var form = new StackPanel { Spacing = 9 };
        form.Children.Add(new TextBlock { Text = "Додати працівника", FontSize = 14, FontWeight = FontWeight.Bold });
        var fields = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto") };
        AddField(fields, 0, 0, "ЛОГІН", _username); AddField(fields, 1, 0, "ІМ’Я", _name); AddField(fields, 0, 1, "ПАРОЛЬ", _password); AddField(fields, 1, 1, "РОЛЬ", _role);
        form.Children.Add(fields);
        var add = new Button { Content = "＋  Створити обліковий запис", HorizontalAlignment = HorizontalAlignment.Left, Background = Brush("#D6EF55"), Foreground = Brush("#1C2408"), FontWeight = FontWeight.Bold }; add.Click += (_, _) => AddAccount();
        form.Children.Add(add); form.Children.Add(_message);
        layout.Children.Add(new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(13), Padding = new Thickness(14), Child = form });

        var listHeader = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        listHeader.Children.Add(new TextBlock { Text = "Працівники", FontSize = 15, FontWeight = FontWeight.Bold });
        listHeader.Children.Add(new TextBlock { Text = "АКТИВНІ ОБЛІКОВІ ЗАПИСИ", FontSize = 9, Foreground = Brush("#A39888"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right });
        layout.Children.Add(listHeader);
        layout.Children.Add(new ScrollViewer { Content = _list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = layout; RefreshList();
    }

    private static void AddField(Grid grid, int column, int row, string title, Control input)
    {
        var field = new StackPanel { Spacing = 5, Margin = new Thickness(0, 0, 8, 8) };
        field.Children.Add(new TextBlock { Text = title, FontSize = 9, Foreground = Brush("#A39888"), FontWeight = FontWeight.SemiBold });
        field.Children.Add(input); Grid.SetColumn(field, column); Grid.SetRow(field, row); grid.Children.Add(field);
    }

    private void AddAccount()
    {
        if (_role.SelectedItem?.ToString() == "Власник" && _current.Role != "Власник") { _message.Text = "Лише власник може створити іншого власника."; return; }
        if (!_service.Add(_username.Text ?? "", _name.Text ?? "", _password.Text ?? "", _role.SelectedItem?.ToString() ?? "", out var error)) { _message.Text = error; return; }
        AuditLogService.Record(_current.DisplayName, _current.Role, "Створення працівника", $"{_name.Text?.Trim()} · {_role.SelectedItem}");
        _username.Text = _name.Text = _password.Text = ""; _message.Text = "Обліковий запис створено."; _message.Foreground = Brush("#D6EF55"); RefreshList();
    }

    private void RefreshList()
    {
        _list.Children.Clear();
        foreach (var account in _service.Accounts)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 2) };
            row.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(11), Background = Brush("#272318"), Child = new TextBlock { Text = account.DisplayName[..1].ToUpperInvariant(), Foreground = Brush("#C7D0DF"), FontSize = 12, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
            var info = new StackPanel { Spacing = 2, Margin = new Thickness(9, 0), VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock { Text = account.DisplayName, FontSize = 11, FontWeight = FontWeight.SemiBold });
            info.Children.Add(new TextBlock { Text = $"@{account.Username}  ·  {account.Role}" + (account.IsActive ? "" : "  ·  ВИМКНЕНО"), FontSize = 9, Foreground = account.IsActive ? Brush("#A39888") : Brush("#E08B62") });
            Grid.SetColumn(info, 1); row.Children.Add(info);
            if (account.Username != _current.Username && (account.Role != "Власник" || _current.Role == "Власник"))
            {
                var toggle = new Button { Content = account.IsActive ? "Вимкнути" : "Увімкнути", Classes = { "secondary" }, VerticalAlignment = VerticalAlignment.Center };
                toggle.Click += (_, _) => { if (_service.SetActive(account.Username, !account.IsActive)) AuditLogService.Record(_current.DisplayName, _current.Role, account.IsActive ? "Деактивація працівника" : "Активація працівника", $"{account.DisplayName} · {account.Username}"); RefreshList(); };
                Grid.SetColumn(toggle, 2); row.Children.Add(toggle);
            }
            _list.Children.Add(new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Child = row });
        }
    }

    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

