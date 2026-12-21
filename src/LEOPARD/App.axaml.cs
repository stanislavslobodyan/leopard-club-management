using Avalonia;
using System.Globalization;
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
        var ukrainian = CultureInfo.GetCultureInfo("uk-UA");
        CultureInfo.DefaultThreadCurrentCulture = ukrainian;
        CultureInfo.DefaultThreadCurrentUICulture = ukrainian;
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
                var viewModel = new MainViewModel(login.SignedInAccount);
                if (viewModel.CanBackupLocalDatabase)
                {
                    try
                    {
                        var backup = new DatabaseBackupService().CreateDailyAutomaticBackup();
                        if (backup is not null) AuditLogService.Record(login.SignedInAccount.DisplayName, login.SignedInAccount.Role, "Автоматична резервна копія", Path.GetFileName(backup));
                    }
                    catch (Exception ex) { viewModel.StatusMessage = $"Не вдалося створити автоматичну копію: {ex.Message}"; }
                }
                var main = new MainWindow { DataContext = viewModel };
                desktop.MainWindow = main;
                main.Show();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
