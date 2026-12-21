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
            await new ClientTimelineWindow(client, viewModel.GetClientTimeline(client.Id), viewModel.GetClientNextReservation(client)).ShowDialog(this);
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
}
