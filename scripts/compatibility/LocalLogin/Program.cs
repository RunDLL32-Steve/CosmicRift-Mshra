// Login server for the local original zone. It answers the client's register and login requests on
// 127.0.0.1 only, keeps accounts in memory until it stops, and never logs names, hashes or tickets.
using System.Collections.Concurrent;
using System.Net;

var port = int.Parse(args[0]);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));
// The client reads the emulator's field names as written, not camelCase.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);
var app = builder.Build();
var accounts = new ConcurrentDictionary<string, Account>(StringComparer.OrdinalIgnoreCase);

app.MapGet("/", () => "Works!");
app.MapPut("/", (Registration request) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.PasswordHash)) return Results.BadRequest();
    var account = new Account(request.Username, request.PasswordHash, request.Email ?? "", DateTime.UtcNow);
    return Results.StatusCode(accounts.TryAdd(request.Username, account) ? StatusCodes.Status201Created : StatusCodes.Status409Conflict);
});
app.MapPost("/", (Login request) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.PasswordHash)) return Results.BadRequest();
    if (!accounts.TryGetValue(request.Username, out var account) || account.PasswordHash != request.PasswordHash) return Results.NotFound();
    return Results.Ok(new { account.Username, account.Email, TicketId = Guid.NewGuid(), account.DateCreated, LastAccessed = DateTime.UtcNow, Permission = 0 });
});
app.Run();

record Registration(string? Username, string? PasswordHash, string? Email);
record Login(string? Username, string? PasswordHash);
record Account(string Username, string PasswordHash, string Email, DateTime DateCreated);
