using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;

var smokeOnly = args.Contains("--smoke", StringComparer.OrdinalIgnoreCase);
var apiUrl = (Environment.GetEnvironmentVariable("REPORTS_API_URL") ?? "http://127.0.0.1:5289").TrimEnd('/');
var baseUrl = apiUrl + "/api/reports/";
var connectionString = Environment.GetEnvironmentVariable("REPORTS_TEST_CONNECTION_STRING")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=TaskedInReportsLocal;Trusted_Connection=True;TrustServerCertificate=True;";
using var http = new HttpClient();
var cases = new (string Route, string Proc, string Query)[] {
    ("creators", "Creator", "spaceId=2143&pageNumber=1&pageSize=3"),
    ("creators", "Creator", "spaceId=2143&pageNumber=2&pageSize=3"),
    ("creators", "Creator", "spaceId=2143&departmentId=9001001&managerId=9003001&search=Seed&startDate=2025-01-01&endDate=2026-12-31"),
    ("creators", "Creator", "spaceId=999&pageNumber=1"),
    ("creators", "Creator", "spaceId=2143&pageNumber=999"),
    ("assignees", "Assignees", "spaceId=2143&pageNumber=1&pageSize=3"),
    ("assignees", "Assignees", "spaceId=2143&pageNumber=2&pageSize=3"),
    ("assignees", "Assignees", "spaceId=2143&departmentId=9001002&managerId=9003002&search=Seed&startDate=2025-01-01&endDate=2026-12-31"),
    ("assignees", "Assignees", "spaceId=999&pageNumber=1"),
    ("assignees", "Assignees", "spaceId=2143&pageNumber=999"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&pageSize=3"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&pageNumber=2&pageSize=3"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&jobId=9002003&search=Seed&startDate=2025-01-01&endDate=2026-12-31"),
    ("team-report", "WorkingHoursTotals", "spaceId=999&pageNumber=1"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&pageNumber=999"),
    ("creators", "Creator", "spaceId=2143&pageSize=1000"),
    ("assignees", "Assignees", "spaceId=2143&pageSize=1000"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&pageSize=1000"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&departmentId=9001004&managerId=9003004"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&search=Seed%20User%2006&startDate=2025-02-06&endDate=2025-02-19"),
    ("team-report", "WorkingHoursTotals", "spaceId=2143&search=Seed%20User%2041"),
    ("creators", "Creator", "spaceId=2143&search=%27%20OR%201%3D1--"),
};
foreach (var test in smokeOnly ? Array.Empty<(string Route, string Proc, string Query)>() : cases)
{
    var parts = test.Query.Split('&').Select(x => x.Split('=', 2)).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]), StringComparer.OrdinalIgnoreCase);
    using var response = await http.GetAsync(baseUrl + test.Route + "?" + test.Query);
    response.EnsureSuccessStatusCode();
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    var data = json.RootElement;
    var items = data.GetProperty("items");
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();
    await using var cmd = new SqlCommand("dbo.Tasks_Reports_" + test.Proc + "_V2", connection) { CommandType = CommandType.StoredProcedure };
    foreach (var (name, value) in parts)
    {
        var type = name.ToLowerInvariant() switch { "startdate" or "enddate" => SqlDbType.Date, "search" => SqlDbType.NVarChar, "pagenumber" or "pagesize" => SqlDbType.Int, _ => SqlDbType.BigInt };
        var parameter = cmd.Parameters.Add("@" + name, type);
        parameter.Value = type switch { SqlDbType.Date => DateTime.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture), SqlDbType.Int => int.Parse(value), SqlDbType.BigInt => long.Parse(value), _ => value };
    }
    await using var reader = await cmd.ExecuteReaderAsync();
    int index = 0; int? count = null;
    while (await reader.ReadAsync())
    {
        if (index >= items.GetArrayLength()) throw new Exception("API omitted row: " + test);
        var properties = items[index].EnumerateObject().ToDictionary(x => x.Name, x => x.Value, StringComparer.OrdinalIgnoreCase);
        for (int i=0; i<reader.FieldCount; i++)
        {
            string name = reader.GetName(i);
            if (name.Equals("TotalCount", StringComparison.OrdinalIgnoreCase)) { count = reader.GetInt32(i); continue; }
            if (!properties.TryGetValue(name, out var value)) throw new Exception($"Missing {name}: {test}");
            object db = reader.GetValue(i);
            bool equal = db switch {
                DBNull => value.ValueKind == JsonValueKind.Null,
                string s => value.GetString() == s,
                DateTime d => value.GetDateTime() == d,
                _ => value.GetDecimal() == Convert.ToDecimal(db, CultureInfo.InvariantCulture)
            };
            if (!equal) throw new Exception($"Mismatch {name}: SQL={db} API={value} test={test}");
        }
        index++;
    }
    if (index != items.GetArrayLength()) throw new Exception("API returned extra rows: " + test);
    var total = data.GetProperty("totalCount");
    int page = parts.TryGetValue("pageNumber", out var pn) ? int.Parse(pn) : 1;
    int? expected = count ?? (page == 1 ? 0 : null);
    if ((total.ValueKind == JsonValueKind.Null ? (int?)null : total.GetInt32()) != expected) throw new Exception("Count mismatch: " + test);
    int size = parts.TryGetValue("pageSize", out var ps) ? int.Parse(ps) : 10;
    if (data.GetProperty("pageNumber").GetInt32() != page || data.GetProperty("pageSize").GetInt32() != size)
        throw new Exception("Pagination metadata mismatch: " + test);
    if (test.Query.Contains("Seed%20User%2006"))
    {
        if (index != 1 || items[0].GetProperty("averageRate").GetDecimal() != 0)
            throw new Exception("Expected a profile without valid ratings.");
    }
    if (test.Query.Contains("Seed%20User%2041"))
    {
        if (index != 1 || items[0].GetProperty("workingHours").GetDecimal() != 0)
            throw new Exception("Expected a profile without timesheets.");
    }
    Console.WriteLine($"PASS {test.Route}?{test.Query} rows={index} total={expected}");
}
foreach (var route in new[] {"creators?spaceId=2143", "assignees?spaceId=2143", "team-report?spaceId=2143"})
{
    var result = await http.GetAsync(baseUrl + route + "&pageNumber=0");
    if ((int)result.StatusCode != 400) throw new Exception("Expected HTTP 400: " + route);
}
var swagger = await http.GetStringAsync(apiUrl + "/swagger/v1/swagger.json");
foreach (var route in new[] {"/api/reports/creators", "/api/reports/assignees", "/api/reports/team-report"})
    if (!swagger.Contains(route)) throw new Exception("Swagger missing " + route);
using var schema = JsonDocument.Parse(swagger);
if (schema.RootElement.GetProperty("paths").EnumerateObject().Count() != 3)
    throw new Exception("Expected exactly three report routes in Swagger.");
foreach (var oldRoute in new[] { "working-hours/totals", "working-hours/details" })
{
    using var response = await http.GetAsync(baseUrl + oldRoute);
    if ((int)response.StatusCode != 404) throw new Exception("Unexpected legacy route: " + oldRoute);
}
Console.WriteLine("PASS validation, three Swagger routes and removed legacy routes");



var invalidQueries = new[]
{
    "", "spaceId=0", "spaceId=-1", "spaceId=abc", "spaceId=9223372036854775808",
    "spaceId=2143&pageNumber=0", "spaceId=2143&pageNumber=-1",
    "spaceId=2143&pageSize=0", "spaceId=2143&pageSize=1001",
    "spaceId=2143&pageNumber=2147483647&pageSize=10",
    "spaceId=2143&startDate=bad-date", "spaceId=2143&startDate=2026-02-30",
    "spaceId=2143&startDate=2026-01-01&endDate=2025-01-01",
    "spaceId=2143&departmentId=-1", "spaceId=2143&managerId=-1",
    "spaceId=2143&search=" + new string('a', 251)
};
int validationCount = 0;
foreach (var route in new[] { "creators", "assignees", "team-report" })
{
    foreach (var query in invalidQueries)
    {
        using var response = await http.GetAsync(baseUrl + route + "?" + query);
        if ((int)response.StatusCode != 400) throw new Exception("Expected 400: " + route + "?" + query);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        CheckProblem(json.RootElement, (int)response.StatusCode);
        if (!json.RootElement.GetProperty("errors").EnumerateArray().Any())
            throw new Exception("Validation errors are missing.");
        validationCount++;
    }
}
using (var response = await http.GetAsync(baseUrl + "team-report?spaceId=2143&jobId=-1"))
{
    if ((int)response.StatusCode != 400) throw new Exception("Negative JobId should fail.");
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    CheckProblem(json.RootElement, (int)response.StatusCode);
    validationCount++;
}
using (var response = await http.PostAsync(baseUrl + "creators", null))
{
    if ((int)response.StatusCode != 405) throw new Exception("Expected HTTP 405.");
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    CheckProblem(json.RootElement, (int)response.StatusCode);
}
using (var response = await http.GetAsync(baseUrl + "missing-report"))
{
    if ((int)response.StatusCode != 404) throw new Exception("Expected HTTP 404.");
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    CheckProblem(json.RootElement, (int)response.StatusCode);
}
Console.WriteLine($"PASS {validationCount} validation cases and unified 404/405 responses");
ResultPatternChecks.Run();
Console.WriteLine(smokeOnly
    ? "Smoke checks completed; SQL comparison cases were skipped (--smoke)."
    : $"Completed {cases.Length} SQL comparison cases.");

static void CheckProblem(JsonElement root, int status)
{
    if (root.GetProperty("status").GetInt32() != status)
        throw new Exception("ProblemDetails status does not match HTTP status.");
    if (string.IsNullOrWhiteSpace(root.GetProperty("title").GetString()) ||
        string.IsNullOrWhiteSpace(root.GetProperty("detail").GetString()))
        throw new Exception("ProblemDetails must include title and detail.");
    var errors = root.GetProperty("errors");
    if (errors.ValueKind != JsonValueKind.Array || errors.GetArrayLength() == 0)
        throw new Exception("Expected a nonempty errors array.");
    foreach (var error in errors.EnumerateArray())
    {
        if (string.IsNullOrWhiteSpace(error.GetProperty("description").GetString()))
            throw new Exception("Missing error description.");
        error.GetProperty("code");
        error.GetProperty("type");
    }
    if (root.TryGetProperty("success", out _) || root.TryGetProperty("data", out _))
        throw new Exception("Legacy ApiResponse envelope found.");
}
