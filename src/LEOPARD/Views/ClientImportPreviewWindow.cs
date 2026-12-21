using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;

namespace LEOPARD.Views;

public sealed class ClientImportPreviewWindow : Window
{
    public ClientImportPreviewWindow(ClientCsvImportResult result, string fileName)
    {
        Title = "Імпорт клієнтів"; Width = 460; Height = 320; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(22), VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(new TextBlock { Text = "Перевірка імпорту", FontSize = 22, FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(new TextBlock { Text = fileName, FontSize = 11, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        content.Children.Add(new TextBlock { Text = $"Готові до імпорту: {result.Records.Count}\nНекоректні рядки: {result.InvalidRows}\nДублікати телефонів будуть пропущені під час запису.", FontSize = 13, TextWrapping = Avalonia.Media.TextWrapping.Wrap, LineHeight = 21 });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 7 };
        var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close(false);
        var import = new Button { Content = "Імпортувати", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408"), IsEnabled = result.Records.Count > 0 }; import.Click += (_, _) => Close(true);
        buttons.Children.Add(cancel); buttons.Children.Add(import); content.Children.Add(buttons); Content = content;
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

