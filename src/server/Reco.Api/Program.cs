using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reco.Api.Hosting;
using Reco.Api.Services;
using Reco.Application;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure;
using Reco.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Settings bridge — registered first so all downstream services can use IAppSettingsService
// (persistence for app_settings / prompt_sets / diary_entries lives in AddInfrastructure, EF Core only).
builder.Services.AddSingleton<IAppSettingsService, AppSettingsService>();
builder.Services.AddSingleton<IAiPromptService, AiPromptService>();

builder.Services.AddSingleton<ISessionHistoryRepository, SessionHistoryRepository>();
builder.Services.AddSingleton<ISessionHistoryService, SessionHistoryService>();
builder.Services.AddSingleton<ISessionContextBuilder, SessionContextBuilder>();
builder.Services.AddSingleton<IPromptSetService, PromptSetService>();

builder.Services.AddHttpClient<GeminiGatewayService>();
builder.Services.AddScoped<IGeminiGatewayService>(sp => sp.GetRequiredService<GeminiGatewayService>());

builder.Services.AddHttpClient<OllamaGatewayService>(client =>
{
    // CPU inference on a local model can take several minutes — give it room
    client.Timeout = TimeSpan.FromMinutes(5);
});
builder.Services.AddScoped<IOllamaGatewayService>(sp => sp.GetRequiredService<OllamaGatewayService>());

builder.Services.AddHttpClient<LastFmGatewayService>();
builder.Services.AddSingleton<IClementineService, ClementineService>();
builder.Services.AddSingleton<IClementineLauncherService, ClementineLauncherService>();
builder.Services.AddSingleton<ILastFmGatewayService, LastFmGatewayService>();
builder.Services.AddSingleton<ISuggestionCacheService, SuggestionCacheService>();
builder.Services.AddSingleton<ITrackEnrichmentService, TrackEnrichmentService>();
builder.Services.AddScoped<IRecommendationOrchestrationService, RecommendationOrchestrationService>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.TryAddScoped<IGeminiGateway, LegacyGeminiGatewayAdapter>();
builder.Services.TryAddScoped<IOllamaGateway, LegacyOllamaGatewayAdapter>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDevPolicy", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// ── Schema ────────────────────────────────────────────────────────────────────
// Apply any pending EF Core migrations (creates schema on fresh installs; runs new migrations on upgrades).
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseBaseline.StampIfNeededAsync(db);
    await db.Database.MigrateAsync();

    // ── Settings seeding ─────────────────────────────────────────────────────
    // Refreshes app_setting_defaults (always upsert), inserts missing defaults into app_settings
    // (user overrides are never touched), then seeds the API keys / Clementine DB path from the
    // environment only when absent. Once present in the DB those env vars are no longer required.
    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
    await sender.Send(new SeedApplicationSettingsCommand(new Dictionary<string, string?>
    {
        [AppSettingKeys.GeminiApiKey] = app.Configuration[AppSettingKeys.GeminiApiKey],
        [AppSettingKeys.LastFmApiKey] = app.Configuration[AppSettingKeys.LastFmApiKey],
        [AppSettingKeys.ClementineDbPath] = app.Configuration[AppSettingKeys.ClementineDbPath],
    }));

    // ── Startup checks ───────────────────────────────────────────────────────
    // Check the effective runtime value (DB + secret env var fallback) so the warning is accurate
    // even when the key was just seeded above. The key itself is never logged (SecretLogFormatter).
    var settings = scope.ServiceProvider.GetRequiredService<IAppSettingsReader>();

    var geminiKey = await settings.GetStringAsync(SettingKey.Create(AppSettingKeys.GeminiApiKey), "");
    if (string.IsNullOrWhiteSpace(geminiKey))
    {
        app.Logger.LogWarning(
            "GEMINI_API_KEY is not set. Configure it via the in-app settings panel " +
            "or set GEMINI_API_KEY in .env.local for the first run. " +
            "All chat requests will fail until it is configured.");
    }
    else
    {
        app.Logger.LogInformation("GEMINI_API_KEY configured ({KeyState})", SecretLogFormatter.Describe(geminiKey));
    }

    var clementineDbPath = await settings.GetStringAsync(SettingKey.Create(AppSettingKeys.ClementineDbPath), "");
    if (string.IsNullOrWhiteSpace(clementineDbPath) || !File.Exists(clementineDbPath))
    {
        app.Logger.LogWarning(
            "Clementine database copy not found at {Path}. " +
            "Local library filtering will be unavailable until configured via the settings panel.",
            string.IsNullOrWhiteSpace(clementineDbPath) ? "(not set)" : clementineDbPath);
    }
    else
    {
        app.Logger.LogInformation("Clementine database copy found at {Path}", clementineDbPath);
    }
}

// ── Middleware ────────────────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("AngularDevPolicy");
    app.UseHttpsRedirection();
}

// Serve the Angular app from wwwroot (production deployment)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

// SPA fallback: any unmatched route returns index.html so Angular routing works
app.MapFallbackToFile("index.html");

app.Run();

// Exposed for WebApplicationFactory in integration tests
public partial class Program { }
