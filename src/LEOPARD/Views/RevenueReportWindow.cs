using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using LEOPARD.ViewModels;
using System.Globalization;
using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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
    private readonly Button _exportPdf = new() { Content = "Зберегти PDF", IsEnabled = false };
    private IReadOnlyList<RevenueDay> _data = [];

    public RevenueReportWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        Title = "Звіт нарахувань LEOPARD"; Width = 650; Height = 650; MinWidth = 430; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(18) };
        content.Children.Add(new TextBlock { Text = "Нарахування за період", FontSize = 22, FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(new TextBlock { Text = "Суми завершених сеансів за кожен день. Це нарахування за послуги, не підтвердження фактичної оплати.", FontSize = 11, Foreground = Brush("#A39888"), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var filters = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        filters.Children.Add(new TextBlock { Text = "Від", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, FontSize = 11 }); filters.Children.Add(_from);
        filters.Children.Add(new TextBlock { Text = "До", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, FontSize = 11 }); filters.Children.Add(_to);
        var generate = new Button { Content = "Показати" }; generate.Click += (_, _) => Build(); filters.Children.Add(generate);
        content.Children.Add(filters);
        content.Children.Add(_summary);
        content.Children.Add(_status);
        content.Children.Add(new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        _export.Click += async (_, _) => await Export();
        _exportPdf.Click += async (_, _) => await ExportPdf();
        content.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _export, _exportPdf } });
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
            row.Children.Add(new TextBlock { Text = day.DateText, FontSize = 10, Foreground = Brush("#A39888"), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
            var track = new Grid { Height = 14, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Margin = new Thickness(5, 0) };
            track.Children.Add(new Border { Background = Brush("#272318"), CornerRadius = new CornerRadius(4) });
            if (max > 0) track.Children.Add(new Border { Background = Brush("#D6EF55"), CornerRadius = new CornerRadius(4), Width = Math.Max(3, 170 * (double)(day.Amount / max)), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left });
            Grid.SetColumn(track, 1); row.Children.Add(track);
            var amount = new TextBlock { Text = day.AmountText, FontSize = 10, Foreground = Brush("#D6EF55"), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            Grid.SetColumn(amount, 2); row.Children.Add(amount);
            _rows.Children.Add(new Border { Background = Brush("#1C1914"), CornerRadius = new CornerRadius(5), Padding = new Thickness(7), Child = row });
        }
        _status.Text = $"Показано {days.Count} днів. День без завершених сеансів має нульове нарахування.";
        _export.IsEnabled = true;
        _exportPdf.IsEnabled = true;
    }

    private async Task ExportPdf()
    {
        var pdf = new FilePickerFileType("PDF") { Patterns = new[] { "*.pdf" }, MimeTypes = new[] { "application/pdf" } };
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Зберегти PDF-звіт нарахувань",
            SuggestedFileName = $"LEOPARD-report-{DateTime.Now:yyyy-MM-dd-HHmm}.pdf",
            DefaultExtension = "pdf", FileTypeChoices = new[] { pdf }
        });
        if (file is null) return;

        try
        {
            QuestPDF.Settings.License = LicenseType.Community;
            var rows = _data.ToArray();
            var total = rows.Sum(item => item.Amount);
            Document.Create(document => document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(34);
                page.DefaultTextStyle(style => style.FontSize(9));
                page.Header().Column(header =>
                {
                    header.Item().Text("LEOPARD · ЗВІТ НАРАХУВАНЬ").FontSize(19).Bold().FontColor("#526018");
                    header.Item().Text($"Період: {rows.First().Date:dd.MM.yyyy} — {rows.Last().Date:dd.MM.yyyy}").FontSize(10);
                });
                page.Content().PaddingVertical(18).Column(body =>
                {
                    body.Item().Background("#EEF2DE").Padding(12).Row(row =>
                    {
                        row.RelativeItem().Column(col => { col.Item().Text("Нараховано за період").FontColor("#555555"); col.Item().Text($"{total.ToString("N2", CultureInfo.GetCultureInfo("uk-UA"))} ₴").FontSize(20).Bold().FontColor("#526018"); });
                        row.RelativeItem().AlignRight().AlignMiddle().Text($"{rows.Length} днів").FontSize(12);
                    });
                    body.Item().PaddingTop(16).Table(table =>
                    {
                        table.ColumnsDefinition(columns => { columns.ConstantColumn(115); columns.RelativeColumn(); columns.ConstantColumn(95); });
                        table.Header(header =>
                        {
                            header.Cell().Background("#252A1D").Padding(7).Text("Дата").FontColor("#FFFFFF").Bold();
                            header.Cell().Background("#252A1D").Padding(7).Text("Денне нарахування").FontColor("#FFFFFF").Bold();
                            header.Cell().Background("#252A1D").Padding(7).AlignRight().Text("Сума").FontColor("#FFFFFF").Bold();
                        });
                        foreach (var day in rows)
                        {
                            var background = day.Date.Day % 2 == 0 ? "#F5F6F1" : "#FFFFFF";
                            table.Cell().Background(background).Padding(6).Text(day.DateText);
                            table.Cell().Background(background).Padding(6).Text(day.Amount > 0 ? "Є завершені сеанси" : "Немає завершених сеансів");
                            table.Cell().Background(background).Padding(6).AlignRight().Text(day.AmountText);
                        }
                    });
                    body.Item().PaddingTop(12).Text("Звіт показує облікові нарахування за завершені сеанси. Він не підтверджує отримання фактичної оплати.").FontSize(8).FontColor("#666666");
                });
                page.Footer().AlignRight().Text(text => { text.Span("LEOPARD · сформовано "); text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm")).SemiBold(); });
            })).GeneratePdf(file.Path.LocalPath);
            _status.Text = $"PDF-звіт збережено: {file.Name}";
        }
        catch (Exception ex) { _status.Text = $"Не вдалося створити PDF: {ex.Message}"; }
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

