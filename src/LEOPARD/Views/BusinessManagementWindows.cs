using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using LEOPARD.Models;
using LEOPARD.Services;
using System.Globalization;
using System.Text;

namespace LEOPARD.Views;

public sealed record PaymentEntry(decimal Amount, string Method, string Note);

public sealed class SessionPaymentWindow : Window
{
    private readonly TextBox _amount = new();
    private readonly ComboBox _method = new() { ItemsSource = new[] { "Готівка", "Картка", "Переказ", "Інше" }, SelectedIndex = 0 };
    private readonly TextBox _note = new() { PlaceholderText = "Необов’язкова примітка" };
    private readonly TextBlock _error = new() { Foreground = Brush("#E08B62"), TextWrapping = TextWrapping.Wrap };

    public SessionPaymentWindow(HistorySessionCard session)
    {
        var due = session.RemainingAmount;
        Title = "Оплата сеансу LEOPARD"; Width = 450; Height = 430; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        _amount.Text = due.ToString("0.00", CultureInfo.InvariantCulture);
        var body = new StackPanel { Spacing = 10, Margin = new Thickness(22), VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(new TextBlock { Text = "Записати оплату", FontSize = 23, FontWeight = FontWeight.Bold });
        body.Children.Add(new TextBlock { Text = $"{session.ClientName} · {session.ComputerLabel} · {session.Game}", FontSize = 11, Foreground = Brush("#A39888"), TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock { Text = $"Нараховано {session.AccruedAmount:0.00} ₴ · вже сплачено {session.PaidAmount:0.00} ₴ · залишок {due:0.00} ₴", FontSize = 11, Foreground = Brush("#D6EF55"), TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock { Text = "Сума платежу, грн", FontSize = 10 }); body.Children.Add(_amount);
        body.Children.Add(new TextBlock { Text = "Спосіб", FontSize = 10 }); body.Children.Add(_method);
        body.Children.Add(new TextBlock { Text = "Примітка", FontSize = 10 }); body.Children.Add(_note); body.Children.Add(_error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close(null);
        var save = new Button { Content = "Записати оплату", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408") }; save.Click += (_, _) => Save(due);
        actions.Children.Add(cancel); actions.Children.Add(save); body.Children.Add(actions);
        Content = new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Margin = new Thickness(12), Child = body };
    }

    private void Save(decimal remaining)
    {
        if (!decimal.TryParse((_amount.Text ?? "").Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0 || amount > remaining + 0.005m)
        { _error.Text = "Вкажи суму більшу за нуль і не більшу за залишок."; return; }
        Close(new PaymentEntry(amount, _method.SelectedItem as string ?? "Готівка", _note.Text?.Trim() ?? ""));
    }
    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

public sealed class PaymentLedgerWindow : Window
{
    private readonly IReadOnlyList<PaymentLedgerEntry> _entries;
    private readonly TextBox _search = new() { PlaceholderText = "Пошук клієнта, ПК, гри або працівника" };
    private readonly StackPanel _rows = new() { Spacing = 6 };
    private IReadOnlyList<PaymentLedgerEntry> _visible = [];
    public PaymentLedgerWindow(LocalClubFeaturesService service)
    {
        _entries=service.GetPayments();Title="Журнал оплат LEOPARD";Width=800;Height=680;MinWidth=500;MinHeight=420;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=Brush("#12110E");Foreground=Brush("#F3EEE4");
        var root=new StackPanel{Spacing=10,Margin=new Thickness(18)};root.Children.Add(new TextBlock{Text="Журнал оплат",FontSize=23,FontWeight=FontWeight.Bold});root.Children.Add(new TextBlock{Text="Фактичні платежі, записані працівниками. Нарахування сеансів сюди автоматично не потрапляють.",FontSize=11,Foreground=Brush("#A39888"),TextWrapping=TextWrapping.Wrap});_search.TextChanged+=(_,_)=>Refresh();root.Children.Add(_search);var export=new Button{Content="Експортувати видимі оплати в CSV",HorizontalAlignment=HorizontalAlignment.Left};export.Click+=async(_,_)=>await Export();root.Children.Add(export);root.Children.Add(new ScrollViewer{Content=_rows,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto});Content=root;Refresh();
    }
    private void Refresh()
    {
        var query=_search.Text?.Trim()??"";_visible=_entries.Where(item=>string.IsNullOrWhiteSpace(query)||$"{item.ClientName} {item.ComputerLabel} {item.Game} {item.Method} {item.Employee} {item.Note}".Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();_rows.Children.Clear();
        foreach(var entry in _visible){var info=new StackPanel{Spacing=3};info.Children.Add(new TextBlock{Text=$"{entry.PaidAtText} · {entry.ClientName} · {entry.ComputerLabel} · {entry.Game}",FontSize=11,FontWeight=FontWeight.SemiBold,TextWrapping=TextWrapping.Wrap});info.Children.Add(new TextBlock{Text=$"{entry.AmountText} · {entry.Method} · {entry.Employee}"+(string.IsNullOrWhiteSpace(entry.Note)?"":$" · {entry.Note}"),FontSize=10,Foreground=Brush("#A39888"),TextWrapping=TextWrapping.Wrap});_rows.Children.Add(new Border{Background=Brush("#1C1914"),BorderBrush=Brush("#3D362C"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(9),Child=info});}
        if(_visible.Count==0)_rows.Children.Add(new TextBlock{Text="Оплат за цим пошуком немає.",Foreground=Brush("#A39888")});
    }
    private async Task Export()
    {
        var csv=new FilePickerFileType("CSV"){Patterns=new[]{"*.csv"},MimeTypes=new[]{"text/csv"}};var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title="Експортувати журнал оплат",SuggestedFileName=$"LEOPARD-payments-{DateTime.Now:yyyy-MM-dd-HHmm}.csv",DefaultExtension="csv",FileTypeChoices=new[]{csv}});if(file is null)return;var text=new StringBuilder("Час;Клієнт;ПК;Гра;Сума, грн;Спосіб;Працівник;Примітка\r\n");foreach(var row in _visible)text.AppendLine(string.Join(';',new[]{row.PaidAt.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture),row.ClientName,row.ComputerLabel,row.Game,row.Amount.ToString("0.00",CultureInfo.InvariantCulture),row.Method,row.Employee,row.Note}.Select(value=>$"\"{value.Replace("\"","\"\"").Replace("\r"," ").Replace("\n"," ")}\"")));await using var stream=await file.OpenWriteAsync();await using var writer=new StreamWriter(stream,new UTF8Encoding(true));await writer.WriteAsync(text.ToString());
    }
    private static IBrush Brush(string value)=>Avalonia.Media.Brush.Parse(value);
}

public sealed record MaintenanceCompletion(string Resolution, decimal Cost);

public sealed class MaintenanceReasonWindow : Window
{
    private readonly TextBox _reason = new() { PlaceholderText = "Наприклад: заміна вентилятора" };
    private readonly TextBlock _error = new() { Foreground = Brush("#E08B62") };
    public MaintenanceReasonWindow(string computer)
    {
        Title = "Обслуговування ПК"; Width = 430; Height = 290; CanResize = false; WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var body = new StackPanel { Spacing = 11, Margin = new Thickness(22), VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(new TextBlock { Text = "Нове обслуговування", FontSize = 22, FontWeight = FontWeight.Bold });
        body.Children.Add(new TextBlock { Text = $"{computer} · вкажи причину, щоб її було видно в історії сервісу.", FontSize = 11, Foreground = Brush("#A39888"), TextWrapping = TextWrapping.Wrap }); body.Children.Add(_reason); body.Children.Add(_error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 7 }; var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close(null); var start = new Button { Content = "Почати", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408") }; start.Click += (_, _) => { if (string.IsNullOrWhiteSpace(_reason.Text)) { _error.Text = "Додай причину обслуговування."; return; } Close(_reason.Text.Trim()); }; actions.Children.Add(cancel); actions.Children.Add(start); body.Children.Add(actions);
        Content = new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Margin = new Thickness(12), Child = body };
    }
    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

public sealed class MaintenanceCompletionWindow : Window
{
    private readonly TextBox _resolution = new() { PlaceholderText = "Що зробили" };
    private readonly TextBox _cost = new() { PlaceholderText = "Вартість, грн (0 якщо безкоштовно)" };
    private readonly TextBlock _error = new() { Foreground = Brush("#E08B62") };
    public MaintenanceCompletionWindow(string computer)
    {
        Title = "Завершити обслуговування"; Width = 440; Height = 340; CanResize = false; WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var body = new StackPanel { Spacing = 10, Margin = new Thickness(22), VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(new TextBlock { Text = "Повернути ПК у зал", FontSize = 22, FontWeight = FontWeight.Bold }); body.Children.Add(new TextBlock { Text = computer, FontSize = 11, Foreground = Brush("#A39888") }); body.Children.Add(new TextBlock { Text = "Виконані роботи", FontSize = 10 }); body.Children.Add(_resolution); body.Children.Add(new TextBlock { Text = "Вартість робіт", FontSize = 10 }); body.Children.Add(_cost); body.Children.Add(_error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 7 }; var cancel = new Button { Content = "Скасувати" }; cancel.Click += (_, _) => Close(null); var finish = new Button { Content = "Завершити", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408") }; finish.Click += (_, _) => Save(); actions.Children.Add(cancel); actions.Children.Add(finish); body.Children.Add(actions);
        Content = new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Margin = new Thickness(12), Child = body };
    }
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_resolution.Text)) { _error.Text = "Опиши виконані роботи."; return; }
        if (!decimal.TryParse((_cost.Text ?? "0").Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) || cost < 0) { _error.Text = "Вартість має бути невід’ємним числом."; return; }
        Close(new MaintenanceCompletion(_resolution.Text.Trim(), cost));
    }
    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

public sealed class MaintenanceHistoryWindow : Window
{
    private readonly LocalClubFeaturesService _service;
    private readonly string _employee;
    private readonly StackPanel _rows = new() { Spacing = 7 };
    public MaintenanceHistoryWindow(LocalClubFeaturesService service, string employee)
    {
        _service = service; _employee = employee; Title = "Історія обслуговування ПК"; Width = 760; Height = 650; MinWidth = 500; MinHeight = 400; WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var root = new StackPanel { Spacing = 10, Margin = new Thickness(18) }; root.Children.Add(new TextBlock { Text = "Історія сервісу", FontSize = 23, FontWeight = FontWeight.Bold }); root.Children.Add(new TextBlock { Text = "Причина, виконані роботи, працівник, тривалість і вартість обслуговування.", FontSize = 11, Foreground = Brush("#A39888") }); root.Children.Add(new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }); Content = root; Refresh();
    }
    private void Refresh()
    {
        _rows.Children.Clear(); foreach (var record in _service.GetMaintenanceHistory())
        {
            var card = new StackPanel { Spacing = 4 }; card.Children.Add(new TextBlock { Text = $"{record.ComputerLabel} · {record.Reason}", FontWeight = FontWeight.SemiBold, FontSize = 12, TextWrapping = TextWrapping.Wrap }); card.Children.Add(new TextBlock { Text = $"{record.PeriodText} · {record.Employee}", FontSize = 10, Foreground = Brush("#A39888"), TextWrapping = TextWrapping.Wrap });
            if (record.CompletedAt is not null) card.Children.Add(new TextBlock { Text = $"Результат: {record.Resolution} · вартість {record.CostText}", FontSize = 10, Foreground = Brush("#D6EF55"), TextWrapping = TextWrapping.Wrap });
            else { var finish = new Button { Content = "Завершити сервіс", HorizontalAlignment = HorizontalAlignment.Left }; finish.Click += async (_, _) => { var result = await new MaintenanceCompletionWindow(record.ComputerLabel).ShowDialog<MaintenanceCompletion?>(this); if (result is not null && _service.CompleteMaintenance(record.Id, result.Resolution, result.Cost, _employee)) { AuditLogService.Record(_employee, "Працівник", "Завершення обслуговування ПК", $"{record.ComputerLabel} · {result.Resolution} · {result.Cost:0.00} грн"); Refresh(); } }; card.Children.Add(finish); }
            _rows.Children.Add(new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(10), Child = card });
        }
        if (_rows.Children.Count == 0) _rows.Children.Add(new TextBlock { Text = "Записів про сервіс поки немає.", Foreground = Brush("#A39888") });
    }
    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

public sealed class BusinessAnalyticsWindow : Window
{
    private readonly LocalClubFeaturesService _service;
    private readonly DatePicker _from = new() { SelectedDate = DateTimeOffset.Now.AddDays(-29) };
    private readonly DatePicker _to = new() { SelectedDate = DateTimeOffset.Now };
    private readonly StackPanel _summary = new() { Spacing = 8 };
    private readonly StackPanel _details = new() { Spacing = 7 };
    public BusinessAnalyticsWindow(LocalClubFeaturesService service)
    {
        _service = service; Title = "Аналітика клубу"; Width = 760; Height = 700; MinWidth = 520; MinHeight = 460; WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var root = new StackPanel { Spacing = 12, Margin = new Thickness(18) }; root.Children.Add(new TextBlock { Text = "Аналітика клубу", FontSize = 23, FontWeight = FontWeight.Bold }); root.Children.Add(new TextBlock { Text = "Нарахування й записані оплати — окремо, за завершеними сеансами.", FontSize = 11, Foreground = Brush("#A39888") });
        var filters = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; filters.Children.Add(_from); filters.Children.Add(_to); var show = new Button { Content = "Показати" }; show.Click += (_, _) => Refresh(); filters.Children.Add(show); root.Children.Add(filters); root.Children.Add(new ScrollViewer { Content = new StackPanel { Spacing = 12, Children = { _summary, _details } }, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }); Content = root; Refresh();
    }
    private void Refresh()
    {
        _summary.Children.Clear(); _details.Children.Clear(); if (_from.SelectedDate is null || _to.SelectedDate is null) return; var start = _from.SelectedDate.Value.Date; var end = _to.SelectedDate.Value.Date; if (end < start || (end-start).TotalDays > 365) { _details.Children.Add(new TextBlock { Text = "Обери період від 1 до 366 днів.", Foreground = Brush("#E08B62") }); return; }
        var report = _service.GetBusinessAnalytics(start, end); var stats = new[] { ($"{report.TotalSessions}", "СЕАНСІВ"), ($"{report.TotalAccrued:N2} ₴", "НАРАХОВАНО"), ($"{report.TotalPaid:N2} ₴", "ОПЛАЧЕНО"), ($"{report.Outstanding:N2} ₴", "ЗАЛИШОК") };
        foreach (var (value,label) in stats) _summary.Children.Add(new Border { Background=Brush("#1C1914"),CornerRadius=new CornerRadius(8),Padding=new Thickness(10),Child=new StackPanel{Spacing=3,Children={new TextBlock{Text=label,FontSize=9,Foreground=Brush("#A39888")},new TextBlock{Text=value,FontSize=17,FontWeight=FontWeight.Bold,Foreground=label=="ОПЛАЧЕНО"?Brush("#55E6D0"):Brush("#D6EF55")}}} });
        _details.Children.Add(new TextBlock { Text = $"Пікова година стартів · {report.PeakHour}", FontSize=13, FontWeight=FontWeight.SemiBold });
        AddRanked("Ігри за кількістю сеансів", report.Games); AddRanked("ПК за кількістю сеансів", report.Computers);
        _details.Children.Add(new TextBlock { Text="Динаміка по днях",FontSize=13,FontWeight=FontWeight.SemiBold,Margin=new Thickness(0,6,0,0) });
        var max=report.Days.Select(day=>day.Accrued).DefaultIfEmpty().Max(); foreach(var day in report.Days.OrderByDescending(item=>item.Date).Take(31)) { var width=max<=0?0:Math.Max(3,260*(double)(day.Accrued/max));var row=new Grid{ColumnDefinitions=new ColumnDefinitions("90,*,100"),Margin=new Thickness(0,2)};row.Children.Add(new TextBlock{Text=day.Date.ToString("dd.MM.yyyy"),FontSize=10,Foreground=Brush("#A39888"),VerticalAlignment=VerticalAlignment.Center});var bar=new Border{Background=Brush("#D6EF55"),CornerRadius=new CornerRadius(4),Width=width,Height=12,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(bar,1);row.Children.Add(bar);var values=new TextBlock{Text=$"{day.Accrued:N2} ₴ · {day.Sessions} сеансів",FontSize=9,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(values,2);row.Children.Add(values);_details.Children.Add(row); }
        if (report.Days.Count==0) _details.Children.Add(new TextBlock { Text="За цей період немає завершених сеансів.",Foreground=Brush("#A39888") });
    }
    private void AddRanked(string title,IReadOnlyList<RankedBusinessMetric> items)
    {
        _details.Children.Add(new TextBlock { Text=title,FontSize=13,FontWeight=FontWeight.SemiBold,Margin=new Thickness(0,6,0,0) });
        if(items.Count==0){_details.Children.Add(new TextBlock{Text="Немає даних",Foreground=Brush("#A39888"),FontSize=10});return;}
        var max=items.Max(item=>item.Count);foreach(var item in items){var row=new Grid{ColumnDefinitions=new ColumnDefinitions("*,70,110")};row.Children.Add(new TextBlock{Text=item.Label,FontSize=10,VerticalAlignment=VerticalAlignment.Center});var bar=new Border{Background=Brush("#55E6D0"),CornerRadius=new CornerRadius(4),Height=9,Width=Math.Max(3,150d*item.Count/max),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(bar,1);row.Children.Add(bar);var value=new TextBlock{Text=$"{item.Count} · {item.Amount:N2} ₴",FontSize=9,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(value,2);row.Children.Add(value);_details.Children.Add(new Border{Background=Brush("#1C1914"),CornerRadius=new CornerRadius(6),Padding=new Thickness(7),Child=row});}
    }
    private static IBrush Brush(string value)=>Avalonia.Media.Brush.Parse(value);
}
