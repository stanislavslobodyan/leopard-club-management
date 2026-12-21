using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LEOPARD.Services;
using System.Globalization;

namespace LEOPARD.Views;

public sealed class ShiftManagementWindow : Window
{
    private readonly LocalClubFeaturesService _service;
    private readonly string _employee;
    private readonly TextBlock _summary = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _opening = new() { PlaceholderText = "Розмінний залишок, грн" };
    private readonly TextBox _income = new() { PlaceholderText = "Фактичні надходження, грн" };
    private readonly TextBox _expenses = new() { PlaceholderText = "Витрати, грн" };
    private readonly TextBox _counted = new() { PlaceholderText = "Готівка при закритті, грн" };
    private readonly TextBox _note = new() { PlaceholderText = "Примітка до зміни" };
    private readonly TextBlock _message = new() { FontSize = 10, Foreground = Brush("#E08B62"), TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _history = new() { Spacing = 5 };

    public ShiftManagementWindow(LocalClubFeaturesService service, string employee)
    {
        _service = service; _employee = employee;
        Title = "Зміна LEOPARD"; Width = 560; Height = 680; MinWidth = 420; MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brush("#12110E"); Foreground = Brush("#F3EEE4");
        var root = new StackPanel { Spacing = 11, Margin = new Thickness(20) };
        root.Children.Add(new TextBlock { Text = "Каса та зміна", FontSize = 24, FontWeight = FontWeight.Bold });
        root.Children.Add(new TextBlock { Text = "Фактичні готівкові суми вводяться вручну. Нарахування за сеансами не вважаються оплатою.", FontSize = 10, Foreground = Brush("#A39888"), TextWrapping = TextWrapping.Wrap });
        root.Children.Add(_summary);
        AddField(root, "Розмінний залишок при відкритті", _opening);
        AddField(root, "Фактичні надходження за зміну", _income);
        AddField(root, "Витрати за зміну", _expenses);
        AddField(root, "Перерахована готівка при закритті", _counted);
        AddField(root, "Примітка", _note);
        root.Children.Add(_message);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
        var open = new Button { Content = "Відкрити зміну", Background = Brush("#D6EF55"), Foreground = Brush("#1C2408") }; open.Click += (_, _) => OpenShift();
        var close = new Button { Content = "Закрити зміну" }; close.Click += (_, _) => CloseShift();
        var refresh = new Button { Content = "Оновити" }; refresh.Click += (_, _) => Refresh();
        actions.Children.Add(open); actions.Children.Add(close); actions.Children.Add(refresh); root.Children.Add(actions);
        root.Children.Add(new TextBlock { Text = "ОСТАННІ ЗМІНИ", FontSize = 10, Foreground = Brush("#A39888"), FontWeight = FontWeight.SemiBold });
        root.Children.Add(new ScrollViewer { Content = _history, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        Content = root; Refresh();
    }

    private void Refresh()
    {
        var current = _service.GetCurrentShift();
        _summary.Text = current is null ? "Зміна зараз закрита." : $"Відкрита {current.OpenedAt:dd.MM.yyyy HH:mm} · {current.Employee}\nРозмінний залишок {Fmt(current.OpeningCash)} ₴ · введено надходжень {Fmt(current.DeclaredIncome)} ₴ · витрат {Fmt(current.Expenses)} ₴";
        _opening.IsEnabled = current is null; _income.IsEnabled = current is not null; _expenses.IsEnabled = current is not null; _counted.IsEnabled = current is not null; _note.IsEnabled = current is not null;
        _history.Children.Clear();
        foreach(var shift in _service.GetRecentShifts())
        {
            var text = shift.IsOpen
                ? $"Відкрита · {shift.OpenedAt:dd.MM HH:mm} · {shift.Employee} · старт {Fmt(shift.OpeningCash)} ₴"
                : $"{shift.OpenedAt:dd.MM HH:mm}—{shift.ClosedAt:HH:mm} · {shift.Employee} · різниця {Fmt(shift.Variance ?? 0)} ₴";
            _history.Children.Add(new Border { Background=Brush("#1C1914"), CornerRadius=new CornerRadius(8), Padding=new Thickness(9), Child=new TextBlock { Text=text, FontSize=10, TextWrapping=TextWrapping.Wrap } });
        }
        if(_history.Children.Count==0)_history.Children.Add(new TextBlock { Text="Історії змін ще немає.",Foreground=Brush("#A39888"),FontSize=10 });
    }
    private void OpenShift()
    {
        if(!Read(_opening,out var opening)){_message.Text="Вкажи невід’ємний розмінний залишок.";return;}
        if(!_service.OpenShift(opening,_employee,_note.Text??"")){_message.Text="Інша зміна вже відкрита або сума некоректна.";return;}
        _message.Foreground=Brush("#D6EF55");_message.Text="Зміну відкрито.";AuditLogService.Record(_employee,"Працівник","Відкриття зміни",$"Розмінний залишок {Fmt(opening)} грн.");Refresh();
    }
    private void CloseShift()
    {
        var current=_service.GetCurrentShift();
        if(current is null){_message.Text="Спочатку відкрий зміну.";return;}
        if(!Read(_income,out var income)||!Read(_expenses,out var expenses)||!Read(_counted,out var counted)){_message.Text="Вкажи невід’ємні суми надходжень, витрат і перерахованої готівки.";return;}
        if(!_service.CloseShift(current.Id,income,expenses,counted,_note.Text??"")){_message.Text="Не вдалося закрити зміну.";return;}
        var variance=counted-(current.OpeningCash+income-expenses);_message.Foreground=Brush(variance==0?"#D6EF55":"#E08B62");_message.Text=$"Зміну закрито. Розрахункова готівка {Fmt(current.OpeningCash+income-expenses)} ₴ · фактична {Fmt(counted)} ₴ · різниця {Fmt(variance)} ₴.";AuditLogService.Record(_employee,"Працівник","Закриття зміни",$"Різниця каси {Fmt(variance)} грн.");Refresh();
    }
    private static void AddField(Panel panel,string label,TextBox box){panel.Children.Add(new TextBlock{Text=label,FontSize=10,Foreground=Brush("#A39888")});panel.Children.Add(box);}
    private static bool Read(TextBox box,out decimal value)=>decimal.TryParse((box.Text??"").Replace(',','.'),NumberStyles.Number,CultureInfo.InvariantCulture,out value)&&value>=0;
    private static string Fmt(decimal value)=>value.ToString("N2",CultureInfo.GetCultureInfo("uk-UA"));
    private static IBrush Brush(string color)=>Avalonia.Media.Brush.Parse(color);
}

public sealed record LoyaltyRedemption(int Points,string Note);

public sealed class LoyaltyRedemptionWindow : Window
{
    private readonly TextBox _points=new(){PlaceholderText="Кількість балів"};
    private readonly TextBox _note=new(){PlaceholderText="На що обміняно"};
    private readonly TextBlock _error=new(){Foreground=Brush("#E08B62"),FontSize=10,TextWrapping=TextWrapping.Wrap};
    private readonly int _available;
    public LoyaltyRedemptionWindow(string name,int available)
    {
        _available=available;Title="Обмін бонусів LEOPARD";Width=430;Height=350;CanResize=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=Brush("#12110E");Foreground=Brush("#F3EEE4");
        var form=new StackPanel{Spacing=12,Margin=new Thickness(22),VerticalAlignment=VerticalAlignment.Center};form.Children.Add(new TextBlock{Text="Обмін бонусів",FontSize=23,FontWeight=FontWeight.Bold});form.Children.Add(new TextBlock{Text=$"{name} · доступно {available} балів",Foreground=Brush("#A39888"),FontSize=11});form.Children.Add(new TextBlock{Text="Бали, які спишуться",FontSize=10});form.Children.Add(_points);form.Children.Add(new TextBlock{Text="Примітка",FontSize=10});form.Children.Add(_note);form.Children.Add(_error);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Spacing=7};var cancel=new Button{Content="Скасувати"};cancel.Click+=(_,_)=>Close(null);var redeem=new Button{Content="Списати бали",Background=Brush("#D6EF55"),Foreground=Brush("#1C2408")};redeem.Click+=(_,_)=>Save();buttons.Children.Add(cancel);buttons.Children.Add(redeem);form.Children.Add(buttons);Content=new Border{Background=Brush("#1C1914"),BorderBrush=Brush("#3D362C"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Margin=new Thickness(12),Child=form};
    }
    private void Save(){if(!int.TryParse(_points.Text,out var points)||points<=0||points>_available){_error.Text="Вкажи кількість у межах доступного балансу бонусів.";return;}if(string.IsNullOrWhiteSpace(_note.Text)){_error.Text="Додай коротку примітку до обміну.";return;}Close(new LoyaltyRedemption(points,_note.Text.Trim()));}
    private static IBrush Brush(string color)=>Avalonia.Media.Brush.Parse(color);
}
