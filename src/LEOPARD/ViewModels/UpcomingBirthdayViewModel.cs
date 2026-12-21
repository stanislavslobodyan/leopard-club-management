namespace LEOPARD.ViewModels;

public sealed record UpcomingBirthdayViewModel(string ClientName, string FavoriteGame, DateTime Birthday, int DaysUntil)
{
    public string DateText => Birthday.ToString("dd.MM");
    public string ReminderText => DaysUntil switch { 0 => "Сьогодні", 1 => "Завтра", _ => $"Через {DaysUntil} дн." };
}
