using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace LEOPARD.Views;

public sealed class ConfirmRestoreWindow : Window
{
    public ConfirmRestoreWindow(string fileName)
    {
        Title = "Відновлення бази LEOPARD"; Width = 440; Height = 230; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(20), VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(new TextBlock { Text = "Відновити резервну копію?", FontSize = 19, FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(new TextBlock { Text = $"Поточна база буде замінена даними з «{fileName}». Перед заміною LEOPARD збереже додаткову копію поточної бази.", FontSize = 11, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close(false);
        var restore = new Button { Content = "Відновити", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408") }; restore.Click += (_, _) => Close(true);
        buttons.Children.Add(cancel); buttons.Children.Add(restore); content.Children.Add(buttons); Content = content;
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

