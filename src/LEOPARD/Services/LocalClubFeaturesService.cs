using LEOPARD.Models;
using Microsoft.Data.Sqlite;

namespace LEOPARD.Services;

public sealed record ClubShift(int Id, DateTime OpenedAt, string Employee, decimal OpeningCash, decimal DeclaredIncome, decimal Expenses, decimal? ClosingCash, DateTime? ClosedAt, string Note)
{
    public bool IsOpen => ClosedAt is null;
    public decimal ExpectedCash => OpeningCash + DeclaredIncome - Expenses;
    public decimal? Variance => ClosingCash is null ? null : ClosingCash - ExpectedCash;
    public string StatusText => IsOpen ? "Зміна відкрита" : "Зміну закрито";
}

public sealed class LocalClubFeaturesService
{
    private readonly string _connectionString;
    public LocalClubFeaturesService()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LEOPARD", "club.sqlite3");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString();
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS ClubShifts(Id INTEGER PRIMARY KEY,OpenedAt TEXT NOT NULL,Employee TEXT NOT NULL,OpeningCash REAL NOT NULL,DeclaredIncome REAL NOT NULL DEFAULT 0,Expenses REAL NOT NULL DEFAULT 0,ClosingCash REAL NULL,ClosedAt TEXT NULL,Note TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS ComputerMaintenance(ComputerId INTEGER PRIMARY KEY,IsActive INTEGER NOT NULL,Reason TEXT NOT NULL,StartedAt TEXT NOT NULL,UpdatedBy TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS LoyaltyRedemptions(Id INTEGER PRIMARY KEY,ClientId INTEGER NOT NULL,CreatedAt TEXT NOT NULL,Points INTEGER NOT NULL,Employee TEXT NOT NULL,Note TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS ClubPreferences(Name TEXT PRIMARY KEY,Value TEXT NOT NULL);
            """;
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open() { var db = new SqliteConnection(_connectionString); db.Open(); return db; }

    public ClubShift? GetCurrentShift()
    {
        using var db=Open(); using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT Id,OpenedAt,Employee,OpeningCash,DeclaredIncome,Expenses,ClosingCash,ClosedAt,Note FROM ClubShifts WHERE ClosedAt IS NULL ORDER BY Id DESC LIMIT 1;";
        using var r=cmd.ExecuteReader(); return r.Read()? ReadShift(r):null;
    }

    public IReadOnlyList<ClubShift> GetRecentShifts(int limit=20)
    {
        using var db=Open(); using var cmd=db.CreateCommand(); cmd.CommandText="SELECT Id,OpenedAt,Employee,OpeningCash,DeclaredIncome,Expenses,ClosingCash,ClosedAt,Note FROM ClubShifts ORDER BY Id DESC LIMIT $limit;"; cmd.Parameters.AddWithValue("$limit",limit);
        using var r=cmd.ExecuteReader(); var list=new List<ClubShift>(); while(r.Read())list.Add(ReadShift(r)); return list;
    }

    public bool OpenShift(decimal openingCash, string employee, string note)
    {
        if(openingCash<0 || GetCurrentShift() is not null)return false;
        using var db=Open(); using var cmd=db.CreateCommand(); cmd.CommandText="INSERT INTO ClubShifts(OpenedAt,Employee,OpeningCash,Note) VALUES($at,$employee,$cash,$note);";
        cmd.Parameters.AddWithValue("$at",DateTime.Now.ToString("O")); cmd.Parameters.AddWithValue("$employee",employee); cmd.Parameters.AddWithValue("$cash",openingCash); cmd.Parameters.AddWithValue("$note",note.Trim()); return cmd.ExecuteNonQuery()==1;
    }

    public bool CloseShift(int id, decimal income, decimal expenses, decimal countedCash, string note)
    {
        if(id<=0 || income<0 || expenses<0 || countedCash<0)return false;
        using var db=Open(); using var cmd=db.CreateCommand(); cmd.CommandText="UPDATE ClubShifts SET DeclaredIncome=$income,Expenses=$expenses,ClosingCash=$counted,ClosedAt=$closed,Note=CASE WHEN $note='' THEN Note ELSE Note || ' · ' || $note END WHERE Id=$id AND ClosedAt IS NULL;";
        cmd.Parameters.AddWithValue("$income",income);cmd.Parameters.AddWithValue("$expenses",expenses);cmd.Parameters.AddWithValue("$counted",countedCash);cmd.Parameters.AddWithValue("$closed",DateTime.Now.ToString("O"));cmd.Parameters.AddWithValue("$note",note.Trim());cmd.Parameters.AddWithValue("$id",id);return cmd.ExecuteNonQuery()==1;
    }

    public IReadOnlyDictionary<int,(string Reason,DateTime StartedAt,string Employee)> GetMaintenance()
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT ComputerId,Reason,StartedAt,UpdatedBy FROM ComputerMaintenance WHERE IsActive=1;";using var r=cmd.ExecuteReader();var result=new Dictionary<int,(string,DateTime,string)>();while(r.Read())result[r.GetInt32(0)]=(r.GetString(1),DateTime.Parse(r.GetString(2)),r.GetString(3));return result;
    }

    public void SetMaintenance(int computerId,bool active,string reason,string employee)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="INSERT INTO ComputerMaintenance(ComputerId,IsActive,Reason,StartedAt,UpdatedBy) VALUES($id,$active,$reason,$at,$employee) ON CONFLICT(ComputerId) DO UPDATE SET IsActive=excluded.IsActive,Reason=excluded.Reason,StartedAt=excluded.StartedAt,UpdatedBy=excluded.UpdatedBy;";
        cmd.Parameters.AddWithValue("$id",computerId);cmd.Parameters.AddWithValue("$active",active?1:0);cmd.Parameters.AddWithValue("$reason",reason.Trim());cmd.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));cmd.Parameters.AddWithValue("$employee",employee);cmd.ExecuteNonQuery();
    }

    public bool RedeemPoints(int clientId,int points,string employee,string note)
    {
        if(clientId<=0||points<=0)return false;using var db=Open();using var tx=db.BeginTransaction();
        using var update=db.CreateCommand();update.Transaction=tx;update.CommandText="UPDATE Clients SET LoyaltyPoints=LoyaltyPoints-$points WHERE Id=$id AND LoyaltyPoints >= $points AND IsArchived=0;";update.Parameters.AddWithValue("$points",points);update.Parameters.AddWithValue("$id",clientId);if(update.ExecuteNonQuery()!=1)return false;
        using var insert=db.CreateCommand();insert.Transaction=tx;insert.CommandText="INSERT INTO LoyaltyRedemptions(ClientId,CreatedAt,Points,Employee,Note) VALUES($id,$at,$points,$employee,$note);";insert.Parameters.AddWithValue("$id",clientId);insert.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));insert.Parameters.AddWithValue("$points",points);insert.Parameters.AddWithValue("$employee",employee);insert.Parameters.AddWithValue("$note",note.Trim());insert.ExecuteNonQuery();tx.Commit();return true;
    }

    public string GetPreference(string name,string fallback)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT Value FROM ClubPreferences WHERE Name=$name;";cmd.Parameters.AddWithValue("$name",name);return cmd.ExecuteScalar() as string ?? fallback;
    }
    public void SetPreference(string name,string value)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="INSERT INTO ClubPreferences(Name,Value) VALUES($name,$value) ON CONFLICT(Name) DO UPDATE SET Value=excluded.Value;";cmd.Parameters.AddWithValue("$name",name);cmd.Parameters.AddWithValue("$value",value);cmd.ExecuteNonQuery();
    }

    private static ClubShift ReadShift(SqliteDataReader r)=>new(r.GetInt32(0),DateTime.Parse(r.GetString(1)),r.GetString(2),r.GetDecimal(3),r.GetDecimal(4),r.GetDecimal(5),r.IsDBNull(6)?null:r.GetDecimal(6),r.IsDBNull(7)?null:DateTime.Parse(r.GetString(7)),r.GetString(8));
}
