using System.Security.Cryptography;
using System.Text.Json;

namespace LEOPARD.Services;

public sealed record EmployeeAccount(string Username, string DisplayName, string Role, string Salt, string PasswordHash, bool IsActive = true);

public sealed class EmployeeAccountService
{
    private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LEOPARD", "employees.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private List<EmployeeAccount> _accounts;

    public EmployeeAccountService()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        _accounts = File.Exists(FilePath) ? JsonSerializer.Deserialize<List<EmployeeAccount>>(File.ReadAllText(FilePath)) ?? [] : [];
    }

    public bool NeedsSetup => _accounts.Count == 0;
    public IReadOnlyList<EmployeeAccount> Accounts => _accounts;

    public bool Add(string username, string displayName, string password, string role, out string error)
    {
        username = username.Trim(); displayName = displayName.Trim();
        if (username.Length < 3 || displayName.Length < 2 || password.Length < 8 || role is not ("Власник" or "Адміністратор" or "Оператор"))
        { error = "Вкажіть логін від 3 символів, ім’я та пароль від 8 символів."; return false; }
        if (_accounts.Any(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
        { error = "Такий логін уже існує."; return false; }
        var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        _accounts.Add(new(username, displayName, role, salt, Hash(password, salt)));
        Save(); error = ""; return true;
    }

    public EmployeeAccount? Authenticate(string username, string password)
    {
        var account = _accounts.FirstOrDefault(a => a.IsActive && a.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
        if (account is null) return null;
        try { return CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(account.PasswordHash), Convert.FromBase64String(Hash(password, account.Salt))) ? account : null; }
        catch (FormatException) { return null; }
    }

    public bool SetActive(string username, bool active)
    {
        var index = _accounts.FindIndex(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (index < 0 || (_accounts[index].Role == "Власник" && active == false && _accounts.Count(a => a.Role == "Власник" && a.IsActive) <= 1)) return false;
        _accounts[index] = _accounts[index] with { IsActive = active }; Save(); return true;
    }

    public bool ChangePassword(string username, string currentPassword, string newPassword, out string error)
    {
        if (Authenticate(username, currentPassword) is null) { error = "Поточний пароль неправильний."; return false; }
        if (newPassword.Length < 8) { error = "Новий пароль має містити щонайменше 8 символів."; return false; }
        var index = _accounts.FindIndex(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (index < 0) { error = "Обліковий запис не знайдений."; return false; }
        var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        _accounts[index] = _accounts[index] with { Salt = salt, PasswordHash = Hash(newPassword, salt) };
        Save(); error = ""; return true;
    }

    private static string Hash(string password, string salt) => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), 210_000, HashAlgorithmName.SHA256, 32));
    private void Save() => File.WriteAllText(FilePath, JsonSerializer.Serialize(_accounts, JsonOptions));
}
