using Microsoft.Data.Sqlite;

namespace LEOPARD.Services;

public sealed class DatabaseBackupService
{
    public string DatabasePath { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LEOPARD", "club.sqlite3");

    public string? CreateDailyAutomaticBackup()
    {
        var folder = Path.Combine(Path.GetDirectoryName(DatabasePath)!, "Backups");
        Directory.CreateDirectory(folder);
        var destination = Path.Combine(folder, $"club-{DateTime.Today:yyyyMMdd}.sqlite3");
        if (!File.Exists(destination)) CreateBackup(destination);
        foreach (var old in Directory.GetFiles(folder, "club-*.sqlite3").OrderByDescending(File.GetLastWriteTimeUtc).Skip(14))
            File.Delete(old);
        return File.Exists(destination) ? destination : null;
    }

    public void CreateBackup(string destination)
    {
        destination = Path.GetFullPath(destination);
        if (string.Equals(destination, DatabasePath, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Вкажи інший файл для резервної копії.");
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using var source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadOnly }.ToString());
        source.Open();
        using var target = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = destination, Mode = SqliteOpenMode.ReadWriteCreate }.ToString());
        target.Open();
        source.BackupDatabase(target);
    }

    public string RestoreBackup(string backupPath)
    {
        backupPath = Path.GetFullPath(backupPath);
        if (!File.Exists(backupPath)) throw new FileNotFoundException("Файл резервної копії не знайдений.", backupPath);
        if (string.Equals(backupPath, DatabasePath, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Обери окремий файл резервної копії.");
        using (var check = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = backupPath, Mode = SqliteOpenMode.ReadOnly }.ToString()))
        {
            check.Open();
            using var command = check.CreateCommand(); command.CommandText = "PRAGMA quick_check;";
            if (!string.Equals(command.ExecuteScalar()?.ToString(), "ok", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Резервна копія пошкоджена або не є базою LEOPARD.");
        }
        var folder = Path.GetDirectoryName(DatabasePath)!; Directory.CreateDirectory(folder);
        var safetyCopy = Path.Combine(folder, $"club-before-restore-{DateTime.Now:yyyyMMdd-HHmmss}.sqlite3");
        CreateBackup(safetyCopy);
        var temp = Path.Combine(folder, $"club-restore-{Guid.NewGuid():N}.sqlite3");
        try
        {
            using var source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = backupPath, Mode = SqliteOpenMode.ReadOnly }.ToString()); source.Open();
            using var target = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temp, Mode = SqliteOpenMode.ReadWriteCreate }.ToString()); target.Open();
            source.BackupDatabase(target);
            File.Move(temp, DatabasePath, true);
            return safetyCopy;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
