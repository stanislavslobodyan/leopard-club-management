using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LEOPARD.Models;
using System.Globalization;

namespace LEOPARD.Views;

public sealed class ClientTimelineWindow : Window
{
    public ClientTimelineWindow(ClientCard client, IEnumerable<HistorySessionCard> history, IEnumerable<ClientBalanceTransaction> balanceTransactions, ReservationCard? nextReservation)
    {
        var sessions = history.OrderByDescending(item => item.EndedAt).ToArray();
        var movements = balanceTransactions.Take(6).ToArray();
        Title = $"LEOPARD — {client.Name}"; Width = 820; Height = 760; MinWidth = 430; MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");

        var content = new StackPanel { Spacing = 15, Margin = new Thickness(22) };
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 2) };
        var initials = string.Join("", client.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(word => word[..1].ToUpperInvariant()));
        heading.Children.Add(new Border { Width = 54, Height = 54, CornerRadius = new CornerRadius(17), Background = Brush("#D6EF55"), Child = new TextBlock { Text = initials, Foreground = Brush("#1C2408"), FontSize = 20, FontWeight = FontWeight.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var identity = new StackPanel { Spacing = 4, Margin = new Thickness(13, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        identity.Children.Add(new TextBlock { Text = client.Name, FontSize = 24, FontWeight = FontWeight.Bold });
        identity.Children.Add(new TextBlock { Text = $"{client.Phone}  ·  {client.Email}  ·  {client.ManagementStatusText}", Foreground = Brush("#A39888"), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis });
        Grid.SetColumn(identity, 1); heading.Children.Add(identity);
        var loyalty = new Border { Background = Brush("#272318"), CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 7), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = $"✦  {client.LoyaltyPoints} балів", Foreground = Brush("#D6EF55"), FontSize = 11, FontWeight = FontWeight.SemiBold } };
        Grid.SetColumn(loyalty, 2); heading.Children.Add(loyalty); content.Children.Add(heading);

        var stats = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 8 };
        AddMetric(stats, 0, "ВІЗИТИ", client.Visits.ToString(), "◷"); AddMetric(stats, 1, "БАЛАНС", client.AccountBalanceText, "₴");
        AddMetric(stats, 2, "УЛЮБЛЕНА ГРА", string.IsNullOrWhiteSpace(client.FavoriteGame) ? "Ще не вказано" : client.FavoriteGame, "✦"); AddMetric(stats, 3, "ОСТАННІЙ ВІЗИТ", client.LastVisitText, "↗");
        content.Children.Add(stats);

        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var monthly = Enumerable.Range(0, 6).Select(offset =>
        {
            var month = monthStart.AddMonths(offset);
            return (Month: month, Amount: sessions.Where(item => item.EndedAt.Year == month.Year && item.EndedAt.Month == month.Month).Sum(item => item.AccruedAmount));
        }).ToArray();
        var peak = monthly.Select(item => item.Amount).DefaultIfEmpty().Max();
        var activity = new StackPanel { Spacing = 8 };
        activity.Children.Add(new TextBlock { Text = "ВІДВІДУВАННЯ ТА НАРАХУВАННЯ · 6 МІСЯЦІВ", FontSize = 9, Foreground = Brush("#A39888"), FontWeight = FontWeight.SemiBold });
        var chart = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*,*"), ColumnSpacing = 8 };
        for (var index = 0; index < monthly.Length; index++)
        {
            var item = monthly[index];
            var height = peak <= 0 ? 4 : Math.Max(4, 46 * (double)(item.Amount / peak));
            var column = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Bottom };
            column.Children.Add(new TextBlock { Text = item.Amount.ToString("0", CultureInfo.GetCultureInfo("uk-UA")) + " ₴", FontSize = 8, Foreground = Brush("#A39888"), HorizontalAlignment = HorizontalAlignment.Center });
            column.Children.Add(new Border { Height = height, Background = Brush(item.Amount == peak && peak > 0 ? "#D6EF55" : "#3D362C"), CornerRadius = new CornerRadius(4, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch });
            column.Children.Add(new TextBlock { Text = item.Month.ToString("MMM", CultureInfo.GetCultureInfo("uk-UA")), FontSize = 8, Foreground = Brush("#A39888"), HorizontalAlignment = HorizontalAlignment.Center });
            Grid.SetColumn(column, index); chart.Children.Add(column);
        }
        activity.Children.Add(chart);
        content.Children.Add(new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(12), Child = activity });

        var next = new Border { Background = Brush("#18231D"), BorderBrush = Brush("#34452D"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(13) };
        var nextStack = new StackPanel { Spacing = 5 };
        nextStack.Children.Add(new TextBlock { Text = "НАСТУПНИЙ ВІЗИТ", FontSize = 9, Foreground = Brush("#A9B493"), FontWeight = FontWeight.SemiBold });
        nextStack.Children.Add(new TextBlock { Text = nextReservation is null ? "Поки без бронювання — час запланувати катку" : $"{nextReservation.StartText}  ·  {nextReservation.ComputerLabel}  ·  {nextReservation.DurationText}", Foreground = Brush("#D6EF55"), FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        if (nextReservation is not null) nextStack.Children.Add(new TextBlock { Text = nextReservation.ClientName, Foreground = Brush("#A39888"), FontSize = 10 });
        next.Child = nextStack; content.Children.Add(next);

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("1.25*,0.9*"), ColumnSpacing = 12 };
        var historyPanel = Panel("ОСТАННІ СЕАНСИ", $"{sessions.Length} у журналі");
        var sessionList = new StackPanel { Spacing = 7, Margin = new Thickness(0, 10, 0, 0) };
        foreach (var session in sessions.Take(8))
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
            row.Children.Add(new TextBlock { Text = session.Game, FontWeight = FontWeight.SemiBold, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis });
            var amount = new TextBlock { Text = session.AmountText, Foreground = Brush("#D6EF55"), FontWeight = FontWeight.Bold, FontSize = 11, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(amount, 1); row.Children.Add(amount);
            var detail = new TextBlock { Text = $"{session.EndedAt:dd.MM.yyyy}  ·  {session.ComputerLabel}  ·  {session.DurationText}", Foreground = Brush("#929BAD"), FontSize = 9, TextTrimming = TextTrimming.CharacterEllipsis }; Grid.SetRow(detail, 1); row.Children.Add(detail);
            sessionList.Children.Add(new Border { Background = Brush("#11141C"), CornerRadius = new CornerRadius(8), Padding = new Thickness(9), Child = row });
        }
        if (sessions.Length == 0) sessionList.Children.Add(new TextBlock { Text = "Завершених сеансів ще немає.", Foreground = Brush("#929BAD"), FontSize = 10 });
        historyPanel.Children.Add(sessionList); body.Children.Add(historyPanel);

        var balancePanel = Panel("РУХ БАЛАНСУ", "Останні операції");
        var movementList = new StackPanel { Spacing = 7, Margin = new Thickness(0, 10, 0, 0) };
        foreach (var movement in movements)
        {
            var color = movement.Amount >= 0 ? "#D6EF55" : "#E08B62";
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
            row.Children.Add(new TextBlock { Text = movement.AtText, FontSize = 10, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            var amount = new TextBlock { Text = movement.AmountText, Foreground = Brush(color), FontWeight = FontWeight.Bold, FontSize = 10, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(amount, 1); row.Children.Add(amount);
            var detail = new TextBlock { Text = string.IsNullOrWhiteSpace(movement.Note) ? movement.Employee : $"{movement.Note} · {movement.Employee}", Foreground = Brush("#929BAD"), FontSize = 9, TextWrapping = TextWrapping.Wrap }; Grid.SetRow(detail, 1); row.Children.Add(detail);
            movementList.Children.Add(new Border { Background = Brush("#11141C"), CornerRadius = new CornerRadius(8), Padding = new Thickness(9), Child = row });
        }
        if (movements.Length == 0) movementList.Children.Add(new TextBlock { Text = "Операцій із балансом ще немає.", Foreground = Brush("#929BAD"), FontSize = 10 });
        balancePanel.Children.Add(movementList); Grid.SetColumn(balancePanel, 1); body.Children.Add(balancePanel);
        content.Children.Add(body);
        Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private static StackPanel Panel(string title, string subtitle)
    {
        var panel = new StackPanel { Spacing = 3, Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 10, Foreground = Brush("#D6EF55"), FontWeight = FontWeight.Bold });
        panel.Children.Add(new TextBlock { Text = subtitle, FontSize = 9, Foreground = Brush("#929BAD") });
        return panel;
    }
    private static void AddMetric(Grid grid, int column, string title, string value, string glyph)
    {
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(new TextBlock { Text = glyph, FontSize = 15, Foreground = Brush("#D6EF55") });
        stack.Children.Add(new TextBlock { Text = title, FontSize = 8, Foreground = Brush("#929BAD"), FontWeight = FontWeight.SemiBold });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 11, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis });
        var border = new Border { Background = Brush("#1C1914"), BorderBrush = Brush("#3D362C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Child = stack };
        Grid.SetColumn(border, column); grid.Children.Add(border);
    }

    private static IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}

