using LEOPARD.Models;
using System.Net.Http.Json;

namespace LEOPARD.Services;

public sealed class HttpClubRepository : IClubRepository
{
    private readonly HttpClient _http;

    public HttpClubRepository(string serverUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(serverUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(8) };
    }

    private T? Get<T>(string path) => _http.GetFromJsonAsync<T>(path).GetAwaiter().GetResult();
    private HttpResponseMessage Send(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        return _http.Send(request);
    }
    private static bool Succeeded(HttpResponseMessage response)
    {
        using (response) return response.IsSuccessStatusCode;
    }
    private int CreateId(string path, object body)
    {
        using var response = Send(HttpMethod.Post, path, body);
        if (!response.IsSuccessStatusCode) return 0;
        return response.Content.ReadFromJsonAsync<CreatedRecord>().GetAwaiter().GetResult()?.Id ?? 0;
    }

    public IReadOnlyList<ClubSession> GetActiveSessions() => Get<List<ClubSession>>("api/sessions/active") ?? [];
    public bool StartSession(int computerId, int clientId, int tariffId, string game, int durationMinutes) =>
        Succeeded(Send(HttpMethod.Post, "api/sessions", new StartSessionRequest(computerId, clientId, tariffId, game, durationMinutes)));
    public void ExtendSession(int id, int minutes) => Succeeded(Send(HttpMethod.Post, $"api/sessions/{id}/extend", new ExtendSessionRequest(minutes)));
    public decimal? EndSession(int id)
    {
        using var response = Send(HttpMethod.Post, $"api/sessions/{id}/end");
        if (!response.IsSuccessStatusCode) return null;
        return response.Content.ReadFromJsonAsync<EndedSession>().GetAwaiter().GetResult()?.Amount;
    }
    public IReadOnlyList<ComputerCard> GetComputers(bool includeArchived = false) => Get<List<ComputerCard>>($"api/computers?includeArchived={includeArchived.ToString().ToLowerInvariant()}") ?? [];
    public IReadOnlyList<ClientCard> GetClients(bool includeArchived = false) => Get<List<ClientCard>>($"api/clients?includeArchived={includeArchived.ToString().ToLowerInvariant()}") ?? [];
    public IReadOnlyList<TariffCard> GetTariffs(bool includeArchived = false) => Get<List<TariffCard>>($"api/tariffs?includeArchived={includeArchived.ToString().ToLowerInvariant()}") ?? [];
    public IReadOnlyList<ReservationCard> GetReservations() => Get<List<ReservationCard>>("api/reservations") ?? [];
    public IReadOnlyList<HistorySessionCard> GetCompletedSessions() => Get<List<HistorySessionCard>>("api/history") ?? [];
    public IReadOnlyList<ClubNotification> GetNotifications() => Get<List<ClubNotification>>("api/notifications") ?? [];
    public decimal GetAccruedAmountForDate(DateTime date) => Get<AccruedResult>($"api/reports/accrued?date={date:yyyy-MM-dd}")?.Amount ?? 0;
    public int GetVisitsForMonth(DateTime date) => Get<VisitsResult>($"api/reports/visits?date={date:yyyy-MM-dd}")?.Count ?? 0;
    public int AddComputer(string label, string zone, string networkName, string processor, string graphicsCard, string memory, string monitor, string storage) =>
        CreateId("api/computers", new ComputerRequest(label, zone, networkName, processor, graphicsCard, memory, monitor, storage));
    public bool UpdateComputer(int id, string label, string zone, string networkName, string processor, string graphicsCard, string memory, string monitor, string storage) =>
        Succeeded(Send(HttpMethod.Put, $"api/computers/{id}", new ComputerRequest(label, zone, networkName, processor, graphicsCard, memory, monitor, storage)));
    public bool SetComputerArchived(int id, bool archived) => Succeeded(Send(HttpMethod.Patch, $"api/computers/{id}/archive", new ArchiveRequest(archived)));
    public int AddClient(string name, string phone, string email, string? birthDate, decimal accountBalance, string note, string favoriteGame = "Інша гра") =>
        CreateId("api/clients", new ClientRequest(name, phone, email, birthDate, accountBalance, note, favoriteGame));
    public bool UpdateClient(int id, string name, string phone, string email, string? birthDate, decimal accountBalance, string note) =>
        Succeeded(Send(HttpMethod.Put, $"api/clients/{id}", new ClientRequest(name, phone, email, birthDate, accountBalance, note)));
    public bool SetClientArchived(int id, bool archived) => Succeeded(Send(HttpMethod.Patch, $"api/clients/{id}/archive", new ArchiveRequest(archived)));
    public bool AdjustClientBalance(int clientId, decimal amount, string note, string employee) => false;
    public IReadOnlyList<ClientBalanceTransaction> GetClientBalanceTransactions(int clientId) => [];
    public int AddTariff(string name, string description, int durationMinutes, decimal packagePrice, string availability, string badge) =>
        CreateId("api/tariffs", new TariffRequest(name, description, durationMinutes, packagePrice, availability, badge));
    public bool UpdateTariff(int id, string name, string description, int durationMinutes, decimal packagePrice, string availability, string badge) =>
        Succeeded(Send(HttpMethod.Put, $"api/tariffs/{id}", new TariffRequest(name, description, durationMinutes, packagePrice, availability, badge)));
    public bool SetTariffArchived(int id, bool archived) => Succeeded(Send(HttpMethod.Patch, $"api/tariffs/{id}/archive", new ArchiveRequest(archived)));
    public bool AddReservation(int computerId, int clientId, DateTime startsAt, int durationMinutes, string note, int? reservationId = null)
    {
        var body = new ReservationRequest(computerId, clientId, startsAt, durationMinutes, note);
        return reservationId is int id ? Succeeded(Send(HttpMethod.Put, $"api/reservations/{id}", body)) : Succeeded(Send(HttpMethod.Post, "api/reservations", body));
    }
    public void CancelReservation(int id) => Succeeded(Send(HttpMethod.Delete, $"api/reservations/{id}"));
    public bool SetReservationOutcome(int id, string outcome) => false;
    public bool AddSessionNotification(int sessionId, string kind, string title, string message) =>
        Succeeded(Send(HttpMethod.Post, "api/notifications", new NotificationRequest(sessionId, kind, title, message)));
    public void MarkNotificationRead(int id) => Succeeded(Send(HttpMethod.Patch, $"api/notifications/{id}/read"));

    private sealed record CreatedRecord(int Id);
    private sealed record EndedSession(decimal Amount);
    private sealed record AccruedResult(decimal Amount);
    private sealed record VisitsResult(int Count);
}

public sealed record StartSessionRequest(int ComputerId, int ClientId, int TariffId, string Game, int DurationMinutes);
public sealed record ExtendSessionRequest(int Minutes = 30);
public sealed record ArchiveRequest(bool Archived);
public sealed record ComputerRequest(string Label, string Zone, string NetworkName, string Processor, string GraphicsCard, string Memory, string Monitor, string Storage);
public sealed record ClientRequest(string Name, string Phone, string Email, string? BirthDate, decimal AccountBalance, string Note, string FavoriteGame = "Інша гра");
public sealed record TariffRequest(string Name, string Description, int DurationMinutes, decimal PackagePrice, string Availability, string Badge);
public sealed record ReservationRequest(int ComputerId, int ClientId, DateTime StartsAt, int DurationMinutes, string Note);
public sealed record NotificationRequest(int SessionId, string Kind, string Title, string Message);
