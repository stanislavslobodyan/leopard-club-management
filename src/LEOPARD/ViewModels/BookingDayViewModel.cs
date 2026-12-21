using LEOPARD.Models;
using System.Globalization;

namespace LEOPARD.ViewModels;

public sealed record BookingDayViewModel(DateTime Date, IReadOnlyList<ReservationCard> Reservations)
{
    public string DayLabel => Date.ToString("ddd", CultureInfo.GetCultureInfo("uk-UA"));
    public string DateLabel => Date.ToString("dd.MM", CultureInfo.GetCultureInfo("uk-UA"));
    public string Summary => Reservations.Count == 0 ? "Вільно" : $"{Reservations.Count} бронь";
    public bool HasReservations => Reservations.Count > 0;
    public bool IsToday => Date.Date == DateTime.Today;
}
