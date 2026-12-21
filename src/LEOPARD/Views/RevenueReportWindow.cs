using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using LEOPARD.ViewModels;
using System.Globalization;
using System.Text;

namespace LEOPARD.Views;

public sealed record RevenueDay(DateTime Date, decimal Amount)
{
    public string DateText => Date.ToString("ddd, dd.MM.yyyy", CultureInfo.GetCultureInfo("uk-UA"));
    public string AmountText => $"{Amount.ToString("0.00", CultureInfo.GetCultureInfo("uk-UA"))} ₴";
}

public sealed class RevenueReportWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly DatePicker _from = new() { SelectedDate = DateTimeOffset.Now.AddDays(-29) };
    private readonly DatePicker _to = new() { SelectedDate = DateTimeOffset.Now };
    private readonly StackPanel _rows = new() { Spacing = 5 };
    private readonly TextBlock _summary = new() { FontSize = 15, FontWeight = Avalonia.Media.FontWeight.Bold };
    private readonly TextBlock _status = new() { FontSize = 10, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly Button _export = new() { Content = "Експортувати CSV", IsEnabled = false };
    private IReadOnlyList<RevenueDay> _data = [];

    public RevenueReportWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        Title = "Звіт нарахувань LEOPARD"; Width = 650; Height = 650; MinWidth = 430; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(18) };
        content.Children.Add(new TextBlock { Text = "Нарахування за період", FontSize = 22, FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(new TextBlock { Text = "Суми завершених сеансів за кожен день. Це нарахування за послуги, не підтвердження фактичної оплати.", FontSize = 11, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var filters = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        filters.Children.Add(new TextBlock { Text = "Від", VerticalAlignment = VerticalAlignment.Center, FontSize = 11 }); filters.Children.Add(_from);
        filters.Children.Add(new TextBlock { Text = "До", VerticalAlignment = VerticalAlignment.Center, FontSize = 11 }); filters.Children.Add(_to);
        var generate = new Button { Content = "Показати" }; generate.Click += (_, _) => Build(); filters.Children.Add(generate);
        content.Children.Add(filters);
        content.Children.Add(_summary);
        content.Children.Add(_status);
        content.Children.Add(new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        _export.Click += async (_, _) => await Export();
        content.Children.Add(_export);
        Content = content;
    }

    private void Build()
    {
        _rows.Children.Clear(); _data = []; _export.IsEnabled = false;
        if (_from.SelectedDate is null || _to.SelectedDate is null) { _status.Text = "Вкажи початкову й кінцеву дати."; return; }
        var start = _from.SelectedDate.Value.Date; var end = _to.SelectedDate.Value.Date;
        if (end < start || (end - start).TotalDays > 365) { _status.Text = "Період має бути від 1 до 366 днів."; return; }
        var days = new List<RevenueDay>();
        for (var date = start; date <= end; date = date.AddDays(1))
            days.Add(new RevenueDay(date, _viewModel.GetAccruedForDate(date)));
        _data = days;
        var total = days.Sum(item => item.Amount);
        _summary.Text = $"Разом · {total.ToString("N2", CultureInfo.GetCultureInfo("uk-UA"))} ₴";
        var max = days.Select(item => item.Amount).DefaultIfEmpty().Max();
        foreach (var day in days)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("125,*,85"), Margin = new Thickness(0, 1) };
            row.Children.Add(new TextBlock { Text = day.DateText, FontSize = 10, Foreground = Brush("#A39888"), VerticalAlignment = VerticalAlignment.Center });
            var track = new Grid { Height = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0) };
            track.Children.Add(new Border { Background = Brush("#272318"), CornerRadius = new CornerRadius(4) });
            if (max > 0) track.Children.Add(new Border { Background = Brush("#D6EF55"), CornerRadius = new CornerRadius(4), Width = Math.Max(3, 170 * (double)(day.Amount / max)), HorizontalAlignment = HorizontalAlignment.Left });
            Grid.SetColumn(track, 1); row.Children.Add(track);
            var amount = new TextBlock { Text = day.AmountText, FontSize = 10, Foreground = Brush("#D6EF55"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(amount, 2); row.Children.Add(amount);
            _rows.Children.Add(new Border { Background = Brush("#1C1914"), CornerRadius = new CornerRadius(5), Padding = new Thickness(7), Child = row });
        }
        _status.Text = $"Показано {days.Count} днів. День без завершених сеансів має нульове нарахування.";
        _export.IsEnabled = true;
    }

    private async Task Export()
    {
        var csv = new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" }, MimeTypes = new[] { "text/csv" } };
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Зберегти звіт нарахувань",
            SuggestedFileName = $"LEOPARD-report-{DateTime.Now:yyyy-MM-dd-HHmm}.csv",
            DefaultExtension = "csv", FileTypeChoices = new[] { csv }
        });
        if (file is null) return;
        var builder = new StringBuilder("Дата;Нараховано, грн\r\n");
        foreach (var row in _data) builder.AppendLine($"{row.Date:yyyy-MM-dd};{row.Amount.ToString("0.00", CultureInfo.InvariantCulture)}");
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteAsync(builder.ToString());
        _status.Text = $"Звіт збережено: {file.Name}";
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

