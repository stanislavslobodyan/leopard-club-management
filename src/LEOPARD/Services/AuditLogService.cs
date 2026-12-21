using System.Text.Json;

namespace LEOPARD.Services;

public sealed record AuditEntry(DateTime At, string Employee, string Role, string Action, string Details)
{
    public string AtText => At.ToString("dd.MM.yyyy HH:mm:ss");
    public string Summary => $"{AtText} · {Employee} ({Role}) · {Action}";
}

public static class AuditLogService
{
    private static readonly object Gate = new();
    private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LEOPARD", "audit.jsonl");
    private static readonly JsonSerializerOptions Options = new();

    public static void Record(string employee, string role, string action, string details)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var line = JsonSerializer.Serialize(new AuditEntry(DateTime.Now, employee, role, action, details), Options);
            lock (Gate) File.AppendAllText(FilePath, line + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static IReadOnlyList<AuditEntry> ReadRecent(int limit = 200)
    {
        if (!File.Exists(FilePath)) return [];
        try
        {
            lock (Gate)
                return File.ReadLines(FilePath).Reverse().Take(limit)
                    .Select(line => { try { return JsonSerializer.Deserialize<AuditEntry>(line, Options); } catch (JsonException) { return null; } })
                    .Where(entry => entry is not null).Cast<AuditEntry>().ToArray();
        }
        catch (IOException) { return []; }
    }
}
