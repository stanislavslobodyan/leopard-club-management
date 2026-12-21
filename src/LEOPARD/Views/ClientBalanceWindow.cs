using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Globalization;

namespace LEOPARD.Views;

public sealed record BalanceAdjustment(decimal Amount, string Note);

public sealed class ClientBalanceWindow : Window
{
    private readonly TextBox _amount = new() { PlaceholderText = "Сума, грн" };
    private readonly TextBox _note = new() { PlaceholderText = "Причина або коментар" };
    private readonly ComboBox _operation = new() { ItemsSource = new[] { "Поповнення", "Списання" }, SelectedIndex = 0 };
    private readonly TextBlock _error = new() { Foreground = Brush("#FF8A80"), TextWrapping = Avalonia.Media.TextWrapping.Wrap };

    public ClientBalanceWindow(string clientName, decimal balance)
    {
        Title = "Зміна балансу клієнта"; Width = 420; Height = 350; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#0B0E13"); Foreground = Brush("#F2F4F7");
        var form = new StackPanel { Spacing = 11, Margin = new Thickness(22), VerticalAlignment = VerticalAlignment.Center };
        form.Children.Add(new TextBlock { Text = "Рух балансу", FontSize = 22, FontWeight = Avalonia.Media.FontWeight.Bold });
        form.Children.Add(new TextBlock { Text = $"{clientName} · Поточний баланс {balance.ToString("0.00", CultureInfo.GetCultureInfo("uk-UA"))} ₴", FontSize = 11, Foreground = Brush("#AAB5C5"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        form.Children.Add(_operation); form.Children.Add(_amount); form.Children.Add(_note); form.Children.Add(_error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 7 };
        var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close(null);
        var save = new Button { Content = "Записати", Background = Brush("#C7F36B"), Foreground = Brush("#10140C") }; save.Click += (_, _) => Save();
        buttons.Children.Add(cancel); buttons.Children.Add(save); form.Children.Add(buttons);
        Content = new Border { Background = Brush("#151A22"), BorderBrush = Brush("#242B36"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Margin = new Thickness(12), Child = form };
    }

    private void Save()
    {
        if (!decimal.TryParse((_amount.Text ?? "").Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
        { _error.Text = "Вкажи суму, більшу за нуль."; return; }
        if (_operation.SelectedIndex == 1) amount = -amount;
        Close(new BalanceAdjustment(amount, _note.Text?.Trim() ?? ""));
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}
