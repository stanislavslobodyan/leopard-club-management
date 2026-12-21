using LEOPARD.Models;

namespace LEOPARD.Services;

public interface IClubRepository
{
    IReadOnlyList<ClubSession> GetActiveSessions();
    bool StartSession(int computerId, int clientId, int tariffId, string game, int durationMinutes);
    void ExtendSession(int id, int minutes);
    decimal? EndSession(int id);
    IReadOnlyList<ComputerCard> GetComputers(bool includeArchived = false);
    IReadOnlyList<ReservationCard> GetReservations();
    int AddComputer(string label, string zone, string networkName, string processor, string graphicsCard, string memory, string monitor, string storage);
    bool UpdateComputer(int id, string label, string zone, string networkName, string processor, string graphicsCard, string memory, string monitor, string storage);
    bool SetComputerArchived(int id, bool archived);
    int AddTariff(string name, string description, int durationMinutes, decimal packagePrice, string availability, string badge);
    bool UpdateTariff(int id, string name, string description, int durationMinutes, decimal packagePrice, string availability, string badge);
    bool SetTariffArchived(int id, bool archived);
    bool AddReservation(int computerId, int clientId, DateTime startsAt, int durationMinutes, string note, int? reservationId = null);
    void CancelReservation(int id);
    bool SetReservationOutcome(int id, string outcome);
    IReadOnlyList<ClientCard> GetClients(bool includeArchived = false);
    int AddClient(string name, string phone, string email, string? birthDate, decimal accountBalance, string note, string favoriteGame = "Інша гра");
    bool UpdateClient(int id, string name, string phone, string email, string? birthDate, decimal accountBalance, string note);
    bool SetClientArchived(int id, bool archived);
    bool AdjustClientBalance(int clientId, decimal amount, string note, string employee);
    IReadOnlyList<ClientBalanceTransaction> GetClientBalanceTransactions(int clientId);
    IReadOnlyList<HistorySessionCard> GetCompletedSessions();
    decimal GetAccruedAmountForDate(DateTime date);
    IReadOnlyList<ClubNotification> GetNotifications();
    bool AddSessionNotification(int sessionId, string kind, string title, string message);
    void MarkNotificationRead(int id);
    int GetVisitsForMonth(DateTime date);
    IReadOnlyList<TariffCard> GetTariffs(bool includeArchived = false);
}
