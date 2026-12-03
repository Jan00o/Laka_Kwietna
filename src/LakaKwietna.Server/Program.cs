using LakaKwietna.Contracts;
using LakaKwietna.Core.Content;
using LakaKwietna.Server.Content;
using LakaKwietna.Server.Hosting;
using LakaKwietna.Server.Hubs;
using LakaKwietna.Server.Sessions;

var builder = WebApplication.CreateBuilder(args);

// Zawartość gry jest wczytywana i sprawdzana przy starcie: serwer z błędnymi danymi nie powinien przyjmować graczy.
var contentPath = Path.GetFullPath(
    builder.Configuration["Content:Path"] ?? "../../data/content",
    builder.Environment.ContentRootPath);
var content = JsonContentLoader.Load(contentPath);
var contentErrors = ContentValidator.Validate(content);
if (contentErrors.Count > 0)
{
    throw new InvalidDataException(
        "Niepoprawna zawartość gry:" + Environment.NewLine + string.Join(Environment.NewLine, contentErrors));
}

builder.Services.AddSingleton(content);
builder.Services.Configure<GameSessionOptions>(builder.Configuration.GetSection(GameSessionOptions.Section));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IClientChannel, HubClientChannel>();
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddHostedService<IdleSessionCleaner>();
builder.Services.AddSignalR().AddJsonProtocol(options => ProtocolJson.Configure(options.PayloadSerializerOptions));

// Gra z innego adresu (np. z serwera, który uruchamia Unity przy „Build And Run”) potrzebuje zgody CORS.
// W trybie deweloperskim zgoda obejmuje każdy adres localhost; inne adresy podaje się w Cors:AllowedOrigins.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var allowLocalhost = builder.Environment.IsDevelopment();
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .SetIsOriginAllowed(origin =>
        allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
        || (allowLocalhost && Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback))
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

app.UseCors();

// Pliki gry WebGL: katalog z wynikiem budowania Unity (domyślnie wwwroot obok serwera).
var webGlPath = Path.GetFullPath(builder.Configuration["WebGL:Path"] ?? "wwwroot", builder.Environment.ContentRootPath);
if (!WebGlFiles.Use(app, webGlPath))
{
    app.Logger.LogInformation("Brak plików gry WebGL w {Path}; serwer udostępnia tylko hub i /health.", webGlPath);
}

app.MapHub<GameHub>(HubRoutes.Game);

app.MapGet("/health", (GameContent gameContent, SessionManager sessions) => new
{
    Status = "ok",
    TileKinds = gameContent.TileKinds.Count,
    GoalCards = gameContent.GoalCards.Count,
    PersonalGoals = gameContent.PersonalGoals.Count,
    Sessions = sessions.Count,
    MaxSessions = sessions.Options.MaxSessions,
});

app.Run();

public partial class Program;
