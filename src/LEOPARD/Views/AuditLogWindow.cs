using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;
using Avalonia.Platform.Storage;
using System.Text;
using System.Globalization;

namespace LEOPARD.Views;

public sealed class AuditLogWindow : Window
{
    private readonly IReadOnlyList<AuditEntry> _entries;
    public AuditLogWindow()
    {
        Title = "Журнал дій LEOPARD"; Width = 760; Height = 620; MinWidth = 480; MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var stack = new StackPanel { Spacing = 9, Margin = new Thickness(18) };
        stack.Children.Add(new TextBlock { Text = "Журнал дій", FontSize = 23, FontWeight = Avalonia.Media.FontWeight.Bold });
        stack.Children.Add(new TextBlock { Text = "Останні 200 входів і змін у програмі на цьому комп’ютері.", FontSize = 11, Foreground = Brush("#A39888") });
        _entries = AuditLogService.ReadRecent();
        var export = new Button { Content = "Експортувати CSV", HorizontalAlignment = HorizontalAlignment.Left, IsEnabled = _entries.Count > 0 };
        export.Click += async (_, _) => await Export();
        stack.Children.Add(export);
        var list = new StackPanel { Spacing = 5 };
        foreach (var entry in _entries)
        {
            var item = new StackPanel { Spacing = 2 };
            item.Children.Add(new TextBlock { Text = entry.Summary, FontSize = 11, FontWeight = Avalonia.Media.FontWeight.SemiBold, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(entry.Details)) item.Children.Add(new TextBlock { Text = entry.Details, FontSize = 10, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            list.Children.Add(new Border { Background = Brush("#1C1914"), CornerRadius = new CornerRadius(7), Padding = new Thickness(10), Child = item });
        }
        if (list.Children.Count == 0) list.Children.Add(new TextBlock { Text = "Записів поки немає.", Foreground = Brush("#A39888") });
        stack.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = stack;
    }

    private async Task Export()
    {
        var csv = new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" }, MimeTypes = new[] { "text/csv" } };
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Експортувати журнал дій",
            SuggestedFileName = $"LEOPARD-audit-{DateTime.Now:yyyy-MM-dd-HHmm}.csv",
            DefaultExtension = "csv", FileTypeChoices = new[] { csv }
        });
        if (file is null) return;
        var text = new StringBuilder("Час;Працівник;Роль;Дія;Деталі\r\n");
        foreach (var entry in _entries)
        {
            var values = new[] { entry.At.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), entry.Employee, entry.Role, entry.Action, entry.Details };
            text.AppendLine(string.Join(';', values.Select(Escape)));
        }
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteAsync(text.ToString());
    }

    private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ")}\"";

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

