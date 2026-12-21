using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class AuditLogWindow : Window
{
    public AuditLogWindow()
    {
        Title = "Журнал дій LEOPARD"; Width = 760; Height = 620; MinWidth = 480; MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#0B0E13"); Foreground = Brush("#F2F4F7");
        var stack = new StackPanel { Spacing = 9, Margin = new Thickness(18) };
        stack.Children.Add(new TextBlock { Text = "Журнал дій", FontSize = 23, FontWeight = Avalonia.Media.FontWeight.Bold });
        stack.Children.Add(new TextBlock { Text = "Останні 200 входів і змін у програмі на цьому комп’ютері.", FontSize = 11, Foreground = Brush("#9BA7B7") });
        var list = new StackPanel { Spacing = 5 };
        foreach (var entry in AuditLogService.ReadRecent())
        {
            var item = new StackPanel { Spacing = 2 };
            item.Children.Add(new TextBlock { Text = entry.Summary, FontSize = 11, FontWeight = Avalonia.Media.FontWeight.SemiBold, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(entry.Details)) item.Children.Add(new TextBlock { Text = entry.Details, FontSize = 10, Foreground = Brush("#9BA7B7"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            list.Children.Add(new Border { Background = Brush("#151A22"), CornerRadius = new CornerRadius(7), Padding = new Thickness(10), Child = item });
        }
        if (list.Children.Count == 0) list.Children.Add(new TextBlock { Text = "Записів поки немає.", Foreground = Brush("#9BA7B7") });
        stack.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = stack;
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}
