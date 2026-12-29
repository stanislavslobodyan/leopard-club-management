using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LEOPARD.ViewModels;
using LEOPARD.Models;
using LEOPARD.Services;
using Avalonia.Platform.Storage;
using System.Globalization;
using System.Text;

namespace LEOPARD.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
        Opened += (_, _) => UpdateCompactState();
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateCompactState();

    private void UpdateCompactState()
    {
        if (DataContext is MainViewModel viewModel)
            viewModel.SetCompact(Bounds.Width < 760);
    }

    private void MinimizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void ToggleMaximizeWindow_Click(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object? sender, RoutedEventArgs e) => Close();

    private async void ManageEmployees_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && viewModel.CanManageEmployees)
            await new EmployeeAccountsWindow(viewModel.Employee).ShowDialog(this);
    }

    private async void ClientTimeline_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ClientCard client } && DataContext is MainViewModel viewModel)
            await new ClientTimelineWindow(client, viewModel.GetClientTimeline(client.Id), viewModel.GetClientBalanceTimeline(client.Id), viewModel.GetClientNextReservation(client)).ShowDialog(this);
    }

    private async void ManageShift_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { LocalFeatures: not null } viewModel) return;
        await new ShiftManagementWindow(viewModel.LocalFeatures, viewModel.EmployeeDisplayName).ShowDialog(this);
        viewModel.RefreshDataCommand.Execute(null);
    }

    private void Accent_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string color } && DataContext is MainViewModel viewModel)
            viewModel.SetAccent(color);
    }

    private async void RedeemLoyalty_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ClientCard client } || DataContext is not MainViewModel viewModel || !viewModel.CanManageRecords || !viewModel.SupportsLocalFeatures) return;
        var result = await new LoyaltyRedemptionWindow(client.Name, client.LoyaltyPoints).ShowDialog<LoyaltyRedemption?>(this);
        if (result is not null) viewModel.RedeemLoyaltyPoints(client.Id, result.Points, result.Note);
    }

    private async void AdjustClientBalance_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ClientCard client } || DataContext is not MainViewModel viewModel || !viewModel.CanManageBalances) return;
        var result = await new ClientBalanceWindow(client.Name, client.AccountBalance).ShowDialog<BalanceAdjustment?>(this);
        if (result is not null) viewModel.AdjustClientBalance(client.Id, result.Amount, result.Note);
    }

    private async void OpenRevenueReport_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
            await new RevenueReportWindow(viewModel).ShowDialog(this);
    }

    private async void OpenBusinessAnalytics_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel { LocalFeatures: not null } viewModel)
            await new BusinessAnalyticsWindow(viewModel.LocalFeatures).ShowDialog(this);
    }

    private async void RecordSessionPayment_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: HistorySessionCard session } || DataContext is not MainViewModel { LocalFeatures: not null } viewModel || !viewModel.CanManageRecords) return;
        var entry = await new SessionPaymentWindow(session).ShowDialog<PaymentEntry?>(this);
        if (entry is not null) viewModel.RecordSessionPayment(session.Id, entry.Amount, entry.Method, entry.Note);
    }

    private async void ManageMaintenance_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ComputerCard computer } || DataContext is not MainViewModel { LocalFeatures: not null } viewModel || !viewModel.CanManageRecords) return;
        var service = viewModel.LocalFeatures;
        if (computer.IsInMaintenance)
        {
            var active = service.GetMaintenanceHistory(computer.Id).FirstOrDefault(item => item.CompletedAt is null);
            if (active is null) return;
            var result = await new MaintenanceCompletionWindow(computer.ComputerLabel).ShowDialog<MaintenanceCompletion?>(this);
            if (result is null || !service.CompleteMaintenance(active.Id, result.Resolution, result.Cost, viewModel.EmployeeDisplayName)) return;
            AuditLogService.Record(viewModel.EmployeeDisplayName, viewModel.EmployeeRole, "Завершення обслуговування ПК", $"{computer.ComputerLabel} · {result.Resolution} · {result.Cost:0.00} грн");
        }
        else
        {
            if (computer.Status is "Активний" or "Заброньований") { viewModel.StatusMessage = "Завершіть сеанс або бронювання перед технічним обслуговуванням ПК."; return; }
            var reason = await new MaintenanceReasonWindow(computer.ComputerLabel).ShowDialog<string?>(this);
            if (string.IsNullOrWhiteSpace(reason)) return;
            service.SetMaintenance(computer.Id, true, reason, viewModel.EmployeeDisplayName);
            AuditLogService.Record(viewModel.EmployeeDisplayName, viewModel.EmployeeRole, "Початок обслуговування ПК", $"{computer.ComputerLabel} · {reason}");
        }
        viewModel.RefreshDataCommand.Execute(null);
    }

    private async void OpenMaintenanceHistory_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { LocalFeatures: not null } viewModel || !viewModel.CanManageRecords) return;
        await new MaintenanceHistoryWindow(viewModel.LocalFeatures, viewModel.EmployeeDisplayName).ShowDialog(this);
        viewModel.RefreshDataCommand.Execute(null);
    }

    private async void OpenPaymentLedger_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel { LocalFeatures: not null } viewModel && viewModel.CanManageRecords)
            await new PaymentLedgerWindow(viewModel.LocalFeatures).ShowDialog(this);
    }

    private async void ChangePassword_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
            await new ChangePasswordWindow(viewModel.Employee).ShowDialog(this);
    }

    private async void ImportClients_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || !viewModel.CanImportClients) return;
        var csv = new FilePickerFileType("CSV") { Patterns = new[] { "*.csv", "*.txt" }, MimeTypes = new[] { "text/csv", "text/plain" } };
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Вибрати CSV зі списком клієнтів", AllowMultiple = false, FileTypeFilter = new[] { csv } });
        if (files.Count == 0) return;
        ClientCsvImportResult import;
        try { import = ClientCsvImportService.Parse(await File.ReadAllTextAsync(files[0].Path.LocalPath, Encoding.UTF8)); }
        catch (Exception ex) { viewModel.StatusMessage = $"Не вдалося прочитати CSV: {ex.Message}"; return; }
        if (await new ClientImportPreviewWindow(import, files[0].Name).ShowDialog<bool?>(this) != true) return;
        viewModel.ImportClients(import);
    }

    private async void SwitchEmployee_Click(object? sender, RoutedEventArgs e)
    {
        var login = new EmployeeLoginWindow();
        await login.ShowDialog(this);
        if (login.SignedInAccount is not null)
        {
            AuditLogService.Record(login.SignedInAccount.DisplayName, login.SignedInAccount.Role, "Зміна працівника", "Робочий простір відкрито під іншим обліковим записом.");
            DataContext = new MainViewModel(login.SignedInAccount);
        }
    }

    private async void AuditLog_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && viewModel.CanManageRecords)
            await new AuditLogWindow().ShowDialog(this);
    }

    private async void ExportHistory_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;
        var csv = new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" }, MimeTypes = new[] { "text/csv" } };
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Експорт історії сеансів",
            SuggestedFileName = $"LEOPARD-history-{DateTime.Today:yyyy-MM-dd}.csv",
            DefaultExtension = "csv",
            FileTypeChoices = new[] { csv }
        });
        if (file is null) return;

        var builder = new StringBuilder();
        builder.AppendLine("Дата завершення;Клієнт;ПК;Гра;Тариф;Тривалість, хв;Нараховано, грн;Бали");
        foreach (var item in viewModel.HistorySessions)
        {
            var fields = new[] { item.EndedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), item.ClientName,
                item.ComputerLabel, item.Game, item.TariffName, item.DurationMinutes.ToString(CultureInfo.InvariantCulture),
                item.AccruedAmount.ToString("0.00", CultureInfo.InvariantCulture), item.PointsAwarded.ToString(CultureInfo.InvariantCulture) };
            builder.AppendLine(string.Join(';', fields.Select(CsvEscape)));
        }
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteAsync(builder.ToString());
        viewModel.StatusMessage = $"Експортовано {viewModel.HistorySessions.Count} сеансів у CSV.";
    }

    private static string CsvEscape(string value) => $"\"{value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ")}\"";

    private async void CreateBackup_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || !viewModel.CanBackupLocalDatabase) return;
        var sqlite = new FilePickerFileType("SQLite backup") { Patterns = new[] { "*.sqlite3", "*.db" } };
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Зберегти резервну копію LEOPARD",
            SuggestedFileName = $"LEOPARD-backup-{DateTime.Now:yyyy-MM-dd-HHmm}.sqlite3",
            DefaultExtension = "sqlite3", FileTypeChoices = new[] { sqlite }
        });
        if (file is null) return;
        try
        {
            new DatabaseBackupService().CreateBackup(file.Path.LocalPath);
            viewModel.StatusMessage = $"Резервну копію збережено: {file.Path.LocalPath}";
            AuditLogService.Record(viewModel.EmployeeDisplayName, viewModel.EmployeeRole, "Створення резервної копії", file.Name);
        }
        catch (Exception ex) { viewModel.StatusMessage = $"Не вдалося створити копію: {ex.Message}"; }
    }

    private async void RestoreBackup_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || !viewModel.CanBackupLocalDatabase) return;
        var sqlite = new FilePickerFileType("SQLite backup") { Patterns = new[] { "*.sqlite3", "*.db" } };
        var file = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Вибрати резервну копію LEOPARD", AllowMultiple = false, FileTypeFilter = new[] { sqlite }
        });
        if (file.Count == 0) return;
        if (await new ConfirmRestoreWindow(file[0].Name).ShowDialog<bool?>(this) != true) return;
        try
        {
            var safetyCopy = new DatabaseBackupService().RestoreBackup(file[0].Path.LocalPath);
            viewModel.RefreshDataCommand.Execute(null);
            viewModel.StatusMessage = $"Базу відновлено. Попередню копію збережено: {Path.GetFileName(safetyCopy)}";
            AuditLogService.Record(viewModel.EmployeeDisplayName, viewModel.EmployeeRole, "Відновлення резервної копії", file[0].Name);
        }
        catch (Exception ex) { viewModel.StatusMessage = $"Не вдалося відновити копію: {ex.Message}"; }
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && ReferenceEquals(e.Source, sender))
            BeginMoveDrag(e);
    }

    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel viewModel)
            return;

        viewModel.SelectedPage = "Сеанси";
    }

    private void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || !e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;

        if (e.Key == Key.K)
        {
            var search = this.FindControl<TextBox>("GlobalSearch");
            if (search?.IsVisible == true)
            {
                search.Focus();
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.N)
        {
            viewModel.StartSessionCommand.Execute(null);
            e.Handled = true;
            return;
        }

        var page = e.Key switch
        {
            Key.D1 or Key.NumPad1 => "Огляд",
            Key.D2 or Key.NumPad2 => "Сеанси",
            Key.D3 or Key.NumPad3 => "Бронювання",
            Key.D4 or Key.NumPad4 => "Комп’ютери",
            Key.D5 or Key.NumPad5 => "Клієнти",
            Key.D6 or Key.NumPad6 => "Тарифи",
            Key.D7 or Key.NumPad7 => "Історія",
            Key.D8 or Key.NumPad8 => "Аналітика",
            _ => null
        };
        if (page is not null)
        {
            viewModel.SelectedPage = page;
            e.Handled = true;
        }
    }
}

