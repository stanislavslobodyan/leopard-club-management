using System.Globalization;

namespace LEOPARD.Services;

public sealed record ClientImportRecord(string Name, string Phone, string Email, string? BirthDate, decimal Balance, string Note, string FavoriteGame);
public sealed record ClientCsvImportResult(IReadOnlyList<ClientImportRecord> Records, int InvalidRows);

public static class ClientCsvImportService
{
    public static ClientCsvImportResult Parse(string content)
    {
        var records = new List<ClientImportRecord>(); var invalid = 0;
        var lines = content.TrimStart('\uFEFF').Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < lines.Length; index++)
        {
            var fields = ParseLine(lines[index]);
            if (index == 0 && fields.Count > 0 && (fields[0].Trim().Equals("Ім’я", StringComparison.OrdinalIgnoreCase) || fields[0].Trim().Equals("Name", StringComparison.OrdinalIgnoreCase))) continue;
            if (fields.Count < 2) { invalid++; continue; }
            var name = fields[0].Trim(); var phone = fields[1].Trim();
            var email = Field(fields, 2); var birth = Field(fields, 3); var balanceText = Field(fields, 4);
            var note = Field(fields, 5); var game = Field(fields, 6);
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            var validBalance = string.IsNullOrWhiteSpace(balanceText) || decimal.TryParse(balanceText.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedBalance) && parsedBalance >= 0;
            var validBirth = string.IsNullOrWhiteSpace(birth) || DateTime.TryParse(birth, CultureInfo.GetCultureInfo("uk-UA"), DateTimeStyles.None, out _) || DateTime.TryParseExact(birth, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
            if (name.Length < 2 || digits.Length is < 7 or > 15 || !validBalance || !validBirth || (!string.IsNullOrWhiteSpace(email) && !email.Contains('@')))
            { invalid++; continue; }
            decimal.TryParse(string.IsNullOrWhiteSpace(balanceText) ? "0" : balanceText.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var balance);
            records.Add(new ClientImportRecord(name, phone, email, string.IsNullOrWhiteSpace(birth) ? null : NormalizeDate(birth), balance, note, string.IsNullOrWhiteSpace(game) ? "Інша гра" : game));
        }
        return new ClientCsvImportResult(records, invalid);
    }

    private static string Field(IReadOnlyList<string> fields, int index) => index < fields.Count ? fields[index].Trim() : "";
    private static string NormalizeDate(string value) => DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact)
        ? exact.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        : DateTime.Parse(value, CultureInfo.GetCultureInfo("uk-UA"), DateTimeStyles.None).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static List<string> ParseLine(string line)
    {
        var fields = new List<string>(); var value = new System.Text.StringBuilder(); var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"' && quoted && i + 1 < line.Length && line[i + 1] == '"') { value.Append('"'); i++; }
            else if (ch == '"') quoted = !quoted;
            else if (ch == ';' && !quoted) { fields.Add(value.ToString()); value.Clear(); }
            else value.Append(ch);
        }
        fields.Add(value.ToString()); return fields;
    }
}
