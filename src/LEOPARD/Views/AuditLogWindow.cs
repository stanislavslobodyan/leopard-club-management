using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Services;
using Avalonia.Platform.Storage;
using System.Globalization;
using System.Text;

namespace LEOPARD.Views;

public sealed class AuditLogWindow : Window
{
    private readonly IReadOnlyList<AuditEntry> _entries;
    private readonly StackPanel _list = new() { Spacing = 5 };
    private readonly TextBox _search = new() { PlaceholderText = "Пошук працівника, дії чи деталей" };
    private readonly ComboBox _action = new() { MinWidth = 170 };
    private IReadOnlyList<AuditEntry> _visibleEntries = [];

    public AuditLogWindow()
    {
        Title = "Журнал дій LEOPARD"; Width = 800; Height = 700; MinWidth = 500; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        _entries = AuditLogService.ReadRecent();
        _action.ItemsSource = new[] { "Усі типи дій" }.Concat(_entries.Select(item => item.Action).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item)).ToArray();
        _action.SelectedIndex = 0; _search.TextChanged += (_, _) => RefreshList(); _action.SelectionChanged += (_, _) => RefreshList();
        var stack = new StackPanel { Spacing = 9, Margin = new Thickness(18) };
        stack.Children.Add(new TextBlock { Text = "Журнал дій", FontSize = 23, FontWeight = Avalonia.Media.FontWeight.Bold });
        stack.Children.Add(new TextBlock { Text = "Останні 200 записів цього комп’ютера. Фільтруй за працівником, дією або приміткою.", FontSize = 11, Foreground = Brush("#A39888") });
        var filters = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        filters.Children.Add(_search); Grid.SetColumn(_action, 1); filters.Children.Add(_action); stack.Children.Add(filters);
        var export = new Button { Content = "Експортувати CSV", HorizontalAlignment = HorizontalAlignment.Left };
        export.Click += async (_, _) => await Export(); stack.Children.Add(export);
        stack.Children.Add(new ScrollViewer { Content = _list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = stack; RefreshList();
    }

    private void RefreshList()
    {
        var query = _search.Text?.Trim() ?? "";
        var selectedAction = _action.SelectedItem as string;
        _visibleEntries = _entries.Where(entry =>
            (string.IsNullOrWhiteSpace(query) || $"{entry.Summary} {entry.Details}".Contains(query, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(selectedAction) || selectedAction == "Усі типи дій" || entry.Action.Equals(selectedAction, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        _list.Children.Clear();
        foreach (var entry in _visibleEntries)
        {
            var item = new StackPanel { Spacing = 2 };
            item.Children.Add(new TextBlock { Text = entry.Summary, FontSize = 11, FontWeight = Avalonia.Media.FontWeight.SemiBold, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(entry.Details)) item.Children.Add(new TextBlock { Text = entry.Details, FontSize = 10, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            _list.Children.Add(new Border { Background = Brush("#1C1914"), CornerRadius = new CornerRadius(7), Padding = new Thickness(10), Child = item });
        }
        if (_visibleEntries.Count == 0) _list.Children.Add(new TextBlock { Text = "За цими фільтрами записів немає.", Foreground = Brush("#A39888") });
    }

    private async Task Export()
    {
        var csv = new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" }, MimeTypes = new[] { "text/csv" } };
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Експортувати журнал дій", SuggestedFileName = $"LEOPARD-audit-{DateTime.Now:yyyy-MM-dd-HHmm}.csv", DefaultExtension = "csv", FileTypeChoices = new[] { csv } });
        if (file is null) return;
        var text = new StringBuilder("Час;Працівник;Роль;Дія;Деталі\r\n");
        foreach (var entry in _visibleEntries)
        {
            var values = new[] { entry.At.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), entry.Employee, entry.Role, entry.Action, entry.Details };
            text.AppendLine(string.Join(';', values.Select(Escape)));
        }
        await using var stream = await file.OpenWriteAsync(); await using var writer = new StreamWriter(stream, new UTF8Encoding(true)); await writer.WriteAsync(text.ToString());
    }

    private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ")}\"";
    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}
