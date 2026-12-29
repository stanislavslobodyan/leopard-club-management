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

public sealed record ClubPayment(int Id, int SessionId, DateTime PaidAt, decimal Amount, string Method, string Employee, string Note);
public sealed record PaymentLedgerEntry(int Id, int SessionId, DateTime PaidAt, string ClientName, string ComputerLabel, string Game, decimal Amount, string Method, string Employee, string Note)
{
    public string AmountText => Amount.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("uk-UA")) + " ₴";
    public string PaidAtText => PaidAt.ToString("dd.MM.yyyy HH:mm");
}
public sealed record SessionPaymentSummary(decimal Accrued, decimal Paid)
{
    public decimal Remaining => Math.Max(0, Accrued - Paid);
    public string StatusText => Paid <= 0 ? "Не оплачено" : Remaining <= 0.005m ? "Оплачено" : $"Частково · залишок {Remaining:0.00} ₴";
}
public sealed record DailyBusinessMetric(DateTime Date, int Sessions, decimal Accrued, decimal Paid);
public sealed record RankedBusinessMetric(string Label, int Count, decimal Amount);
public sealed record BusinessAnalytics(IReadOnlyList<DailyBusinessMetric> Days, IReadOnlyList<RankedBusinessMetric> Games, IReadOnlyList<RankedBusinessMetric> Computers, string PeakHour, int TotalSessions, decimal TotalAccrued, decimal TotalPaid)
{
    public decimal Outstanding => Math.Max(0, TotalAccrued - TotalPaid);
}
public sealed record MaintenanceRecord(int Id, int ComputerId, string ComputerLabel, string Reason, DateTime StartedAt, DateTime? CompletedAt, string Employee, string? Resolution, decimal Cost)
{
    public string PeriodText => CompletedAt is null ? $"З {StartedAt:dd.MM.yyyy HH:mm} · триває" : $"{StartedAt:dd.MM.yyyy HH:mm} — {CompletedAt:dd.MM.yyyy HH:mm}";
    public string CostText => Cost.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("uk-UA")) + " ₴";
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
            CREATE TABLE IF NOT EXISTS ComputerMaintenanceHistory(Id INTEGER PRIMARY KEY,ComputerId INTEGER NOT NULL,Reason TEXT NOT NULL,StartedAt TEXT NOT NULL,CompletedAt TEXT NULL,Employee TEXT NOT NULL,Resolution TEXT NULL,Cost REAL NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS ClubPayments(Id INTEGER PRIMARY KEY,SessionId INTEGER NOT NULL,PaidAt TEXT NOT NULL,Amount REAL NOT NULL,Method TEXT NOT NULL,Employee TEXT NOT NULL,Note TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS LoyaltyRedemptions(Id INTEGER PRIMARY KEY,ClientId INTEGER NOT NULL,CreatedAt TEXT NOT NULL,Points INTEGER NOT NULL,Employee TEXT NOT NULL,Note TEXT NOT NULL DEFAULT '');
            CREATE TABLE IF NOT EXISTS ClubPreferences(Name TEXT PRIMARY KEY,Value TEXT NOT NULL);
            """;
        cmd.ExecuteNonQuery();
        using var migrate = db.CreateCommand();
        migrate.CommandText = "INSERT INTO ComputerMaintenanceHistory(ComputerId,Reason,StartedAt,Employee) SELECT m.ComputerId,m.Reason,m.StartedAt,m.UpdatedBy FROM ComputerMaintenance m WHERE m.IsActive=1 AND NOT EXISTS(SELECT 1 FROM ComputerMaintenanceHistory h WHERE h.ComputerId=m.ComputerId AND h.CompletedAt IS NULL);";
        migrate.ExecuteNonQuery();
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
        using var db=Open();using var tx=db.BeginTransaction();
        if(active)
        {
            using var history=db.CreateCommand();history.Transaction=tx;history.CommandText="INSERT INTO ComputerMaintenanceHistory(ComputerId,Reason,StartedAt,Employee) VALUES($id,$reason,$at,$employee);";history.Parameters.AddWithValue("$id",computerId);history.Parameters.AddWithValue("$reason",reason.Trim());history.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));history.Parameters.AddWithValue("$employee",employee);history.ExecuteNonQuery();
            using var state=db.CreateCommand();state.Transaction=tx;state.CommandText="INSERT INTO ComputerMaintenance(ComputerId,IsActive,Reason,StartedAt,UpdatedBy) VALUES($id,1,$reason,$at,$employee) ON CONFLICT(ComputerId) DO UPDATE SET IsActive=1,Reason=excluded.Reason,StartedAt=excluded.StartedAt,UpdatedBy=excluded.UpdatedBy;";state.Parameters.AddWithValue("$id",computerId);state.Parameters.AddWithValue("$reason",reason.Trim());state.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));state.Parameters.AddWithValue("$employee",employee);state.ExecuteNonQuery();
        }
        else
        {
            using var history=db.CreateCommand();history.Transaction=tx;history.CommandText="UPDATE ComputerMaintenanceHistory SET CompletedAt=$at,Resolution=$resolution WHERE Id=(SELECT Id FROM ComputerMaintenanceHistory WHERE ComputerId=$id AND CompletedAt IS NULL ORDER BY Id DESC LIMIT 1);";history.Parameters.AddWithValue("$id",computerId);history.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));history.Parameters.AddWithValue("$resolution",reason.Trim());history.ExecuteNonQuery();
            using var state=db.CreateCommand();state.Transaction=tx;state.CommandText="UPDATE ComputerMaintenance SET IsActive=0,Reason=$reason,StartedAt=$at,UpdatedBy=$employee WHERE ComputerId=$id;";state.Parameters.AddWithValue("$id",computerId);state.Parameters.AddWithValue("$reason",reason.Trim());state.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));state.Parameters.AddWithValue("$employee",employee);state.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public IReadOnlyList<MaintenanceRecord> GetMaintenanceHistory(int? computerId=null)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT h.Id,h.ComputerId,COALESCE(c.Label,'ПК'),h.Reason,h.StartedAt,h.CompletedAt,h.Employee,h.Resolution,h.Cost FROM ComputerMaintenanceHistory h LEFT JOIN Computers c ON c.Id=h.ComputerId WHERE $id IS NULL OR h.ComputerId=$id ORDER BY h.StartedAt DESC LIMIT 500;";cmd.Parameters.AddWithValue("$id",computerId is null?DBNull.Value:computerId.Value);using var r=cmd.ExecuteReader();var rows=new List<MaintenanceRecord>();while(r.Read())rows.Add(new(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),DateTime.Parse(r.GetString(4)),r.IsDBNull(5)?null:DateTime.Parse(r.GetString(5)),r.GetString(6),r.IsDBNull(7)?null:r.GetString(7),Convert.ToDecimal(r.GetValue(8))));return rows;
    }

    public bool CompleteMaintenance(int id,string resolution,decimal cost,string employee)
    {
        if(id<=0||cost<0||string.IsNullOrWhiteSpace(resolution))return false;using var db=Open();using var tx=db.BeginTransaction();using var update=db.CreateCommand();update.Transaction=tx;update.CommandText="UPDATE ComputerMaintenanceHistory SET CompletedAt=$at,Resolution=$resolution,Cost=$cost WHERE Id=$id AND CompletedAt IS NULL;";update.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));update.Parameters.AddWithValue("$resolution",resolution.Trim());update.Parameters.AddWithValue("$cost",cost);update.Parameters.AddWithValue("$id",id);if(update.ExecuteNonQuery()!=1)return false;using var state=db.CreateCommand();state.Transaction=tx;state.CommandText="UPDATE ComputerMaintenance SET IsActive=0,UpdatedBy=$employee WHERE ComputerId=(SELECT ComputerId FROM ComputerMaintenanceHistory WHERE Id=$id);";state.Parameters.AddWithValue("$employee",employee);state.Parameters.AddWithValue("$id",id);state.ExecuteNonQuery();tx.Commit();return true;
    }

    public SessionPaymentSummary GetPaymentSummary(int sessionId)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT COALESCE(s.ChargeAmount,MAX(0,(julianday(COALESCE(s.EndedAt,s.PlannedEnd))-julianday(s.StartedAt))*24*COALESCE(s.HourlyRateSnapshot,t.PricePerHour,0))),COALESCE((SELECT SUM(p.Amount) FROM ClubPayments p WHERE p.SessionId=s.Id),0) FROM Sessions s LEFT JOIN Tariffs t ON t.Id=s.TariffId WHERE s.Id=$id;";cmd.Parameters.AddWithValue("$id",sessionId);using var r=cmd.ExecuteReader();return r.Read()?new(Convert.ToDecimal(r.GetValue(0)),Convert.ToDecimal(r.GetValue(1))):new(0,0);
    }

    public bool RecordPayment(int sessionId,decimal amount,string method,string employee,string note)
    {
        if(sessionId<=0||amount<=0||string.IsNullOrWhiteSpace(method))return false;var summary=GetPaymentSummary(sessionId);if(amount>summary.Remaining+0.005m)return false;using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="INSERT INTO ClubPayments(SessionId,PaidAt,Amount,Method,Employee,Note) SELECT s.Id,$at,$amount,$method,$employee,$note FROM Sessions s WHERE s.Id=$id AND s.EndedAt IS NOT NULL;";cmd.Parameters.AddWithValue("$at",DateTime.Now.ToString("O"));cmd.Parameters.AddWithValue("$amount",amount);cmd.Parameters.AddWithValue("$method",method.Trim());cmd.Parameters.AddWithValue("$employee",employee);cmd.Parameters.AddWithValue("$note",note.Trim());cmd.Parameters.AddWithValue("$id",sessionId);return cmd.ExecuteNonQuery()==1;
    }

    public IReadOnlyList<PaymentLedgerEntry> GetPayments(int limit=500)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT p.Id,p.SessionId,p.PaidAt,cl.Name,c.Label,s.Game,p.Amount,p.Method,p.Employee,p.Note FROM ClubPayments p JOIN Sessions s ON s.Id=p.SessionId JOIN Clients cl ON cl.Id=s.ClientId JOIN Computers c ON c.Id=s.ComputerId ORDER BY p.PaidAt DESC LIMIT $limit;";cmd.Parameters.AddWithValue("$limit",limit);using var r=cmd.ExecuteReader();var rows=new List<PaymentLedgerEntry>();while(r.Read())rows.Add(new(r.GetInt32(0),r.GetInt32(1),DateTime.Parse(r.GetString(2)),r.GetString(3),r.GetString(4),r.GetString(5),Convert.ToDecimal(r.GetValue(6)),r.GetString(7),r.GetString(8),r.GetString(9)));return rows;
    }

    public BusinessAnalytics GetBusinessAnalytics(DateTime start,DateTime end)
    {
        using var db=Open();var days=new List<DailyBusinessMetric>();using(var cmd=db.CreateCommand()){cmd.CommandText="SELECT date(s.EndedAt),COUNT(*),COALESCE(SUM(COALESCE(s.ChargeAmount,MAX(0,(julianday(s.EndedAt)-julianday(s.StartedAt))*24*COALESCE(s.HourlyRateSnapshot,t.PricePerHour,0)))),0),COALESCE(SUM((SELECT SUM(p.Amount) FROM ClubPayments p WHERE p.SessionId=s.Id)),0) FROM Sessions s LEFT JOIN Tariffs t ON t.Id=s.TariffId WHERE s.EndedAt IS NOT NULL AND date(s.EndedAt)>=date($start) AND date(s.EndedAt)<=date($end) GROUP BY date(s.EndedAt) ORDER BY date(s.EndedAt);";cmd.Parameters.AddWithValue("$start",start.ToString("yyyy-MM-dd"));cmd.Parameters.AddWithValue("$end",end.ToString("yyyy-MM-dd"));using var r=cmd.ExecuteReader();while(r.Read())days.Add(new(DateTime.Parse(r.GetString(0)),r.GetInt32(1),Convert.ToDecimal(r.GetValue(2)),Convert.ToDecimal(r.GetValue(3))));}
        var games=ReadRanked(db,"SELECT s.Game,COUNT(*),COALESCE(SUM(COALESCE(s.ChargeAmount,MAX(0,(julianday(s.EndedAt)-julianday(s.StartedAt))*24*COALESCE(s.HourlyRateSnapshot,t.PricePerHour,0)))),0) FROM Sessions s LEFT JOIN Tariffs t ON t.Id=s.TariffId WHERE s.EndedAt IS NOT NULL AND date(s.EndedAt)>=date($start) AND date(s.EndedAt)<=date($end) GROUP BY s.Game ORDER BY COUNT(*) DESC LIMIT 5;",start,end);
        var computers=ReadRanked(db,"SELECT c.Label,COUNT(*),COALESCE(SUM(COALESCE(s.ChargeAmount,MAX(0,(julianday(s.EndedAt)-julianday(s.StartedAt))*24*COALESCE(s.HourlyRateSnapshot,t.PricePerHour,0)))),0) FROM Sessions s JOIN Computers c ON c.Id=s.ComputerId LEFT JOIN Tariffs t ON t.Id=s.TariffId WHERE s.EndedAt IS NOT NULL AND date(s.EndedAt)>=date($start) AND date(s.EndedAt)<=date($end) GROUP BY c.Label ORDER BY COUNT(*) DESC LIMIT 5;",start,end);
        string peak;using(var cmd=db.CreateCommand()){cmd.CommandText="SELECT strftime('%H:00',StartedAt),COUNT(*) FROM Sessions WHERE EndedAt IS NOT NULL AND date(EndedAt)>=date($start) AND date(EndedAt)<=date($end) GROUP BY strftime('%H',StartedAt) ORDER BY COUNT(*) DESC LIMIT 1;";cmd.Parameters.AddWithValue("$start",start.ToString("yyyy-MM-dd"));cmd.Parameters.AddWithValue("$end",end.ToString("yyyy-MM-dd"));using var r=cmd.ExecuteReader();peak=r.Read()?r.GetString(0):"—";}
        return new(days,games,computers,peak,days.Sum(x=>x.Sessions),days.Sum(x=>x.Accrued),days.Sum(x=>x.Paid));
    }

    private static IReadOnlyList<RankedBusinessMetric> ReadRanked(SqliteConnection db,string sql,DateTime start,DateTime end)
    {
        using var cmd=db.CreateCommand();cmd.CommandText=sql;cmd.Parameters.AddWithValue("$start",start.ToString("yyyy-MM-dd"));cmd.Parameters.AddWithValue("$end",end.ToString("yyyy-MM-dd"));using var r=cmd.ExecuteReader();var rows=new List<RankedBusinessMetric>();while(r.Read())rows.Add(new(r.GetString(0),r.GetInt32(1),Convert.ToDecimal(r.GetValue(2))));return rows;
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
