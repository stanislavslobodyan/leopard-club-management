using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using LEOPARD.Models;

namespace LEOPARD.Views;

public sealed class ClientTimelineWindow : Window
{
    public ClientTimelineWindow(ClientCard client, IEnumerable<HistorySessionCard> history, IEnumerable<ClientBalanceTransaction> balanceTransactions, ReservationCard? nextReservation)
    {
        var sessions = history.OrderByDescending(item => item.EndedAt).ToArray();
        Title = $"Картка клієнта — {client.Name}"; Width = 700; Height = 650; MinWidth = 420; MinHeight = 450;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#0B0E13"); Foreground = Brush("#F2F4F7");
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(20) };
        content.Children.Add(new TextBlock { Text = client.Name, FontSize = 24, FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(new TextBlock { Text = $"{client.Phone}  ·  {client.Email}  ·  Улюблена гра: {client.FavoriteGame}", Foreground = Brush("#AAB5C5"), FontSize = 12 });
        var stats = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*") };
        AddMetric(stats, 0, "ВІЗИТИ", client.Visits.ToString()); AddMetric(stats, 1, "БАЛАНС", client.AccountBalanceText);
        AddMetric(stats, 2, "БАЛИ", client.LoyaltyPoints.ToString()); AddMetric(stats, 3, "ОСТАННІЙ ВІЗИТ", client.LastVisitText);
        content.Children.Add(stats);
        content.Children.Add(new Border { Background = Brush("#151A22"), BorderBrush = Brush("#242B36"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(11), Child = new StackPanel { Spacing = 3, Children = { new TextBlock { Text = "Найближче бронювання", FontWeight = Avalonia.Media.FontWeight.Bold }, new TextBlock { Text = nextReservation is null ? "Немає майбутніх бронювань" : $"{nextReservation.StartText} · {nextReservation.ComputerLabel} · {nextReservation.DurationText}", Foreground = Brush("#9CCBFF"), TextWrapping = Avalonia.Media.TextWrapping.Wrap } } } });
        var movements = balanceTransactions.Take(6).ToArray();
        content.Children.Add(new TextBlock { Text = $"Рух балансу · {movements.Length} останніх операцій", FontSize = 14, FontWeight = Avalonia.Media.FontWeight.Bold });
        foreach (var movement in movements)
        {
            var color = movement.Amount >= 0 ? "#C7F36B" : "#FFB454";
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            row.Children.Add(new StackPanel { Spacing = 2, Children = { new TextBlock { Text = $"{movement.AtText} · {movement.Employee}", FontSize = 10, FontWeight = Avalonia.Media.FontWeight.SemiBold }, new TextBlock { Text = string.IsNullOrWhiteSpace(movement.Note) ? movement.BalanceText : $"{movement.Note} · {movement.BalanceText}", FontSize = 9, Foreground = Brush("#9BA7B7"), TextWrapping = Avalonia.Media.TextWrapping.Wrap } } });
            var amount = new TextBlock { Text = movement.AmountText, Foreground = Brush(color), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(amount, 1); row.Children.Add(amount);
            content.Children.Add(new Border { Background = Brush("#151A22"), CornerRadius = new CornerRadius(6), Padding = new Thickness(8), Child = row });
        }
        if (movements.Length == 0) content.Children.Add(new TextBlock { Text = "Операцій із балансом ще немає.", Foreground = Brush("#9BA7B7"), FontSize = 10 });
        content.Children.Add(new TextBlock { Text = $"Історія сеансів · {sessions.Length}", FontSize = 15, FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Thickness(0, 3, 0, 0) });
        var list = new StackPanel { Spacing = 6 };
        foreach (var session in sessions)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
            row.Children.Add(new TextBlock { Text = $"{session.EndedAt:dd.MM.yyyy HH:mm} · {session.ComputerLabel} · {session.Game}", FontWeight = Avalonia.Media.FontWeight.SemiBold, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis });
            row.Children.Add(new TextBlock { Text = session.AmountText, Foreground = Brush("#C7F36B"), VerticalAlignment = VerticalAlignment.Center }); Grid.SetColumn(row.Children[1], 1);
            row.Children.Add(new TextBlock { Text = $"{session.TariffName} · {session.DurationText} · {session.PointsText}", Foreground = Brush("#9BA7B7"), FontSize = 11 }); Grid.SetRow(row.Children[2], 1);
            list.Children.Add(new Border { Background = Brush("#151A22"), CornerRadius = new CornerRadius(7), Padding = new Thickness(10), Child = row });
        }
        if (sessions.Length == 0) list.Children.Add(new TextBlock { Text = "Завершених сеансів ще немає.", Foreground = Brush("#9BA7B7") });
        content.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = content;
    }

    private static void AddMetric(Grid grid, int column, string title, string value)
    {
        var stack = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 7, 0) };
        stack.Children.Add(new TextBlock { Text = title, FontSize = 9, Foreground = Brush("#8B97A8") });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 12, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var border = new Border { Background = Brush("#151A22"), CornerRadius = new CornerRadius(7), Padding = new Thickness(9), Child = stack };
        Grid.SetColumn(border, column); grid.Children.Add(border);
    }

    private static Avalonia.Media.IBrush Brush(string value) => Avalonia.Media.Brush.Parse(value);
}
