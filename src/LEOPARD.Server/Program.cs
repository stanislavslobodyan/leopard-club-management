using LEOPARD.Services;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var repository = new ClubRepository();

app.MapGet("/api/health", () => Results.Ok(new
{
    service = "LEOPARD",
    status = "ready",
    version = typeof(ClubRepository).Assembly.GetName().Version?.ToString() ?? "unknown",
    serverTime = DateTimeOffset.Now
}));

app.MapGet("/api/computers", (bool? includeArchived) => Results.Ok(repository.GetComputers(includeArchived ?? false)));
app.MapGet("/api/clients", (bool? includeArchived) => Results.Ok(repository.GetClients(includeArchived ?? false)));
app.MapGet("/api/tariffs", (bool? includeArchived) => Results.Ok(repository.GetTariffs(includeArchived ?? false)));
app.MapGet("/api/sessions/active", () => Results.Ok(repository.GetActiveSessions()));
app.MapGet("/api/reservations", () => Results.Ok(repository.GetReservations()));
app.MapGet("/api/history", () => Results.Ok(repository.GetCompletedSessions()));
app.MapGet("/api/reports/accrued", (DateOnly? date) =>
    Results.Ok(new { date = date ?? DateOnly.FromDateTime(DateTime.Today), amount = repository.GetAccruedAmountForDate((date ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue)) }));
app.MapGet("/api/reports/visits", (DateOnly? date) =>
    Results.Ok(new { count = repository.GetVisitsForMonth((date ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue)) }));
app.MapGet("/api/notifications", () => Results.Ok(repository.GetNotifications()));

app.MapPost("/api/sessions", (StartSessionRequest request) =>
    repository.StartSession(request.ComputerId, request.ClientId, request.TariffId, request.Game, request.DurationMinutes)
        ? Results.Created("/api/sessions/active", new { status = "started" })
        : Results.Conflict(new { error = "ПК недоступний, запис архівний або бронювання конфліктує з часом." }));
app.MapPost("/api/sessions/{id:int}/extend", (int id, ExtendSessionRequest request) =>
{
    repository.ExtendSession(id, request.Minutes);
    return Results.NoContent();
});
app.MapPost("/api/sessions/{id:int}/end", (int id) => repository.EndSession(id) is decimal amount
    ? Results.Ok(new { amount })
    : Results.NotFound(new { error = "Активний сеанс не знайдений." }));

app.MapPost("/api/computers", (ComputerRequest request) =>
{
    var id = repository.AddComputer(request.Label, request.Zone, request.NetworkName, request.Processor,
        request.GraphicsCard, request.Memory, request.Monitor, request.Storage);
    return id > 0 ? Results.Created($"/api/computers/{id}", new { id }) : Results.Conflict(new { error = "Не вдалося додати ПК." });
});
app.MapPut("/api/computers/{id:int}", (int id, ComputerRequest request) => repository.UpdateComputer(id, request.Label,
    request.Zone, request.NetworkName, request.Processor, request.GraphicsCard, request.Memory, request.Monitor, request.Storage)
        ? Results.NoContent() : Results.Conflict(new { error = "Не вдалося оновити ПК." }));
app.MapPatch("/api/computers/{id:int}/archive", (int id, ArchiveRequest request) => repository.SetComputerArchived(id, request.Archived)
    ? Results.NoContent() : Results.Conflict(new { error = "ПК зайнятий або його не знайдено." }));

app.MapPost("/api/clients", (ClientRequest request) =>
{
    var id = repository.AddClient(request.Name, request.Phone, request.Email, request.BirthDate, request.AccountBalance,
        request.Note, request.FavoriteGame);
    return id > 0 ? Results.Created($"/api/clients/{id}", new { id }) : Results.Conflict(new { error = "Не вдалося додати клієнта." });
});
app.MapPut("/api/clients/{id:int}", (int id, ClientRequest request) => repository.UpdateClient(id, request.Name,
    request.Phone, request.Email, request.BirthDate, request.AccountBalance, request.Note)
        ? Results.NoContent() : Results.Conflict(new { error = "Не вдалося оновити клієнта." }));
app.MapPatch("/api/clients/{id:int}/archive", (int id, ArchiveRequest request) => repository.SetClientArchived(id, request.Archived)
    ? Results.NoContent() : Results.Conflict(new { error = "Клієнт зайнятий або його не знайдено." }));

app.MapPost("/api/tariffs", (TariffRequest request) =>
{
    var id = repository.AddTariff(request.Name, request.Description, request.DurationMinutes, request.PackagePrice,
        request.Availability, request.Badge);
    return id > 0 ? Results.Created($"/api/tariffs/{id}", new { id }) : Results.Conflict(new { error = "Не вдалося додати тариф." });
});
app.MapPut("/api/tariffs/{id:int}", (int id, TariffRequest request) => repository.UpdateTariff(id, request.Name,
    request.Description, request.DurationMinutes, request.PackagePrice, request.Availability, request.Badge)
        ? Results.NoContent() : Results.Conflict(new { error = "Не вдалося оновити тариф." }));
app.MapPatch("/api/tariffs/{id:int}/archive", (int id, ArchiveRequest request) => repository.SetTariffArchived(id, request.Archived)
    ? Results.NoContent() : Results.Conflict(new { error = "Тариф використовується сеансом або його не знайдено." }));

app.MapPost("/api/reservations", (ReservationRequest request) => repository.AddReservation(request.ComputerId,
    request.ClientId, request.StartsAt.LocalDateTime, request.DurationMinutes, request.Note)
        ? Results.Created("/api/reservations", new { status = "created" })
        : Results.Conflict(new { error = "Час бронювання конфліктує з іншим записом." }));
app.MapPut("/api/reservations/{id:int}", (int id, ReservationRequest request) => repository.AddReservation(request.ComputerId,
    request.ClientId, request.StartsAt.LocalDateTime, request.DurationMinutes, request.Note, id)
        ? Results.NoContent() : Results.Conflict(new { error = "Не вдалося оновити бронювання." }));
app.MapDelete("/api/reservations/{id:int}", (int id) => { repository.CancelReservation(id); return Results.NoContent(); });
app.MapPost("/api/notifications", (NotificationRequest request) => repository.AddSessionNotification(request.SessionId,
    request.Kind, request.Title, request.Message)
        ? Results.Created("/api/notifications", new { status = "created" })
        : Results.Conflict(new { error = "Сповіщення вже існує." }));
app.MapPatch("/api/notifications/{id:int}/read", (int id) => { repository.MarkNotificationRead(id); return Results.NoContent(); });

app.Run();

public sealed record StartSessionRequest(int ComputerId, int ClientId, int TariffId, string Game, int DurationMinutes);
public sealed record ExtendSessionRequest(int Minutes = 30);
public sealed record ArchiveRequest(bool Archived);
public sealed record ComputerRequest(string Label, string Zone, string NetworkName, string Processor, string GraphicsCard, string Memory, string Monitor, string Storage);
public sealed record ClientRequest(string Name, string Phone, string Email, string? BirthDate, decimal AccountBalance, string Note, string FavoriteGame = "Інша гра");
public sealed record TariffRequest(string Name, string Description, int DurationMinutes, decimal PackagePrice, string Availability, string Badge);
public sealed record ReservationRequest(int ComputerId, int ClientId, DateTimeOffset StartsAt, int DurationMinutes, string Note);
public sealed record NotificationRequest(int SessionId, string Kind, string Title, string Message);
