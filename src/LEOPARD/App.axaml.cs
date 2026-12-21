using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LEOPARD.ViewModels;
using LEOPARD.Views;
using LEOPARD.Services;

namespace LEOPARD;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var login = new EmployeeLoginWindow();
            desktop.MainWindow = login;
            login.Closed += (_, _) =>
            {
                if (login.SignedInAccount is null) { desktop.Shutdown(); return; }
                AuditLogService.Record(login.SignedInAccount.DisplayName, login.SignedInAccount.Role, "Вхід", "Працівник увійшов у систему.");
                var main = new MainWindow { DataContext = new MainViewModel(login.SignedInAccount) };
                desktop.MainWindow = main;
                main.Show();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
