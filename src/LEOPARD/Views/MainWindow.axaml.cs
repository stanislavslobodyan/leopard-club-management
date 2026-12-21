using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LEOPARD.ViewModels;
using LEOPARD.Models;
using LEOPARD.Services;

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
