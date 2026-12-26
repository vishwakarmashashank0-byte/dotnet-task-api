// Advanced .NET Task API - learning project (currently learning backend development).
// JWT (HS256) concept, validation, pagination/search, consistent error handling.
// Run: dotnet run  -> http://localhost:5000/health
// Demo login: demo@example.com / demo1234
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
app.UseCors();

var secret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "dev-secret-change-me";
var tasks = new List<TaskItem>
{
    new(1, "Learn .NET backend", false, "high"),
    new(2, "Practice JWT auth", false, "medium")
};
var nextId = 3;

string B64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
string SignJwt(string email)
{
    var head = B64(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
    var exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
    var body = B64(Encoding.UTF8.GetBytes($"{{\"sub\":\"{email}\",\"role\":\"learner\",\"exp\":{exp}}}"));
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
    return $"{head}.{body}.{B64(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{head}.{body}")))}";
}
bool VerifyJwt(string? token)
{
    if (string.IsNullOrWhiteSpace(token)) return false;
    var parts = token.Split('.');
    if (parts.Length != 3) return false;
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
    var expected = B64(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{parts[0]}.{parts[1]}")));
    if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(parts[2]))) return false;
    try
    {
        var json = Encoding.UTF8.GetString(Convert.FromBase64String(parts[1].Replace('-', '+').Replace('_', '/').PadRight((parts[1].Length + 3) / 4 * 4, '=')));
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("exp").GetInt64() > DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
    catch { return false; }
}
bool Authorized(HttpRequest req) =>
    req.Headers.Authorization.ToString().StartsWith("Bearer ") &&
    VerifyJwt(req.Headers.Authorization.ToString()[7..]);
IResult Error(int status, string code, string message, object? details = null) =>
    Results.Json(new { error = new { code, message, details } }, statusCode: status);
List<string> Validate(TaskInput input, bool partial = false)
{
    var errors = new List<string>();
    if ((!partial || input.Title != null) && (input.Title == null || input.Title.Trim().Length is < 3 or > 100))
        errors.Add("title must be 3-100 characters");
    if (input.Priority != null && input.Priority is not ("low" or "medium" or "high"))
        errors.Add("priority must be low, medium or high");
    return errors;
}

app.MapGet("/health", () => new { status = "UP", service = "dotnet-task-api" });
app.MapPost("/api/auth/login", (LoginInput input) =>
    input.Email == "demo@example.com" && input.Password == "demo1234"
        ? Results.Ok(new { token = SignJwt(input.Email) })
        : Error(401, "INVALID_CREDENTIALS", "Invalid email or password"));
app.MapGet("/api/tasks", (string? q, string? done, int page = 1, int limit = 10) =>
{
    page = Math.Max(1, page); limit = Math.Clamp(limit, 1, 50);
    var items = tasks.Where(t => q == null || t.Title.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    if (done != null) items = items.Where(t => t.Done.ToString().ToLower() == done).ToList();
    var total = items.Count;
    return Results.Ok(new
    {
        data = items.Skip((page - 1) * limit).Take(limit),
        pagination = new { page, limit, total, pages = Math.Max(1, (int)Math.Ceiling(total / (double)limit)) }
    });
});
app.MapGet("/api/tasks/{id:int}", (int id) =>
    tasks.FirstOrDefault(t => t.Id == id) is { } task ? Results.Ok(task) : Error(404, "NOT_FOUND", "Task not found"));
app.MapPost("/api/tasks", (HttpRequest req, TaskInput input) =>
{
    if (!Authorized(req)) return Error(401, "UNAUTHORIZED", "Valid Bearer JWT required");
    var errors = Validate(input);
    if (errors.Count > 0) return Error(422, "VALIDATION_ERROR", "Validation failed", errors);
    var task = new TaskItem(nextId++, input.Title!.Trim(), input.Done ?? false, input.Priority ?? "medium");
    tasks.Add(task);
    return Results.Created($"/api/tasks/{task.Id}", task);
});
app.MapPut("/api/tasks/{id:int}", (HttpRequest req, int id, TaskInput input) =>
{
    if (!Authorized(req)) return Error(401, "UNAUTHORIZED", "Valid Bearer JWT required");
    var errors = Validate(input, partial: true);
    if (errors.Count > 0) return Error(422, "VALIDATION_ERROR", "Validation failed", errors);
    var i = tasks.FindIndex(t => t.Id == id);
    if (i < 0) return Error(404, "NOT_FOUND", "Task not found");
    tasks[i] = tasks[i] with
    {
        Title = input.Title?.Trim() ?? tasks[i].Title,
        Done = input.Done ?? tasks[i].Done,
        Priority = input.Priority ?? tasks[i].Priority
    };
    return Results.Ok(tasks[i]);
});
app.MapDelete("/api/tasks/{id:int}", (HttpRequest req, int id) =>
{
    if (!Authorized(req)) return Error(401, "UNAUTHORIZED", "Valid Bearer JWT required");
    return tasks.RemoveAll(t => t.Id == id) > 0
        ? Results.Ok(new { deleted = true, id })
        : Error(404, "NOT_FOUND", "Task not found");
});

var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
app.Run($"http://0.0.0.0:{port}");

record TaskItem(int Id, string Title, bool Done, string Priority);
record TaskInput(string? Title, bool? Done, string? Priority);
record LoginInput(string Email, string Password);
