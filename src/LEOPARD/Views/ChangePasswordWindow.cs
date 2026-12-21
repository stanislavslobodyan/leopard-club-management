using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class ChangePasswordWindow : Window
{
    private readonly EmployeeAccount _employee;
    private readonly EmployeeAccountService _service = new();
    private readonly TextBox _current = new() { PlaceholderText = "Поточний пароль", PasswordChar = '●' };
    private readonly TextBox _next = new() { PlaceholderText = "Новий пароль (від 8 символів)", PasswordChar = '●' };
    private readonly TextBox _confirm = new() { PlaceholderText = "Повтори новий пароль", PasswordChar = '●' };
    private readonly TextBlock _message = new() { FontSize = 10, Foreground = Brush("#E08B62"), TextWrapping = Avalonia.Media.TextWrapping.Wrap };

    public ChangePasswordWindow(EmployeeAccount employee)
    {
        _employee = employee; Title = "Зміна пароля"; Width = 410; Height = 380; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var content = new StackPanel { Spacing = 11, Margin = new Thickness(22), VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(new TextBlock { Text = "Змінити пароль", FontSize = 22, FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(new TextBlock { Text = $"Обліковий запис · {employee.Username}", FontSize = 11, Foreground = Brush("#A39888") });
        content.Children.Add(_current); content.Children.Add(_next); content.Children.Add(_confirm); content.Children.Add(_message);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 7 };
        var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close();
        var save = new Button { Content = "Зберегти пароль", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408") }; save.Click += (_, _) => Save();
        buttons.Children.Add(cancel); buttons.Children.Add(save); content.Children.Add(buttons);
        Content = new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Margin = new Thickness(12), Child = content };
    }

    private void Save()
    {
        if (_next.Text != _confirm.Text) { _message.Text = "Новий пароль і його повтор не збігаються."; return; }
        if (!_service.ChangePassword(_employee.Username, _current.Text ?? "", _next.Text ?? "", out var error)) { _message.Text = error; return; }
        AuditLogService.Record(_employee.DisplayName, _employee.Role, "Зміна пароля", "Працівник змінив власний пароль.");
        Close(true);
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

