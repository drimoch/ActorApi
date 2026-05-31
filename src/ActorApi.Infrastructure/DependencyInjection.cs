using ActorApi.Domain.Repositories;
using ActorApi.Domain.Scrapers;
using ActorApi.Domain.Services;
using ActorApi.Infrastructure.BackgroundServices;
using ActorApi.Infrastructure.Repositories;
using ActorApi.Infrastructure.Scrapers;
using ActorApi.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ActorApi.Infrastructure;

/// <summary>
/// Extension method that wires up all Infrastructure-layer services.
/// Call once from <c>Program.cs</c>:
/// <code>
///   builder.Services.AddInfrastructure();
/// </code>
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // ── Repository (Singleton: in-memory store must survive across requests) ──
        services.AddSingleton<IActorRepository, InMemoryActorRepository>();

        // ── Scraper providers (Strategy pattern) ──────────────────────────────────
        // ImdbScraperProvider uses Playwright (headless Chromium) for fetching —
        // no HttpClient needed. To add a new data source: implement
        // IActorScraperProvider and add one line here.
        services.AddSingleton<IActorScraperProvider, ImdbScraperProvider>();
        services.AddSingleton<IActorScraperProvider, RottenTomatoesScraperProvider>();

        // ── Application services ──────────────────────────────────────────────────
        services.AddScoped<IActorService, ActorService>();

        // ── Background seeder (Singleton via AddHostedService) ────────────────────
        services.AddHostedService<DatabaseSeederService>();

        return services;
    }
}
