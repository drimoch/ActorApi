using ActorApi.Domain.Exceptions;
using ActorApi.Domain.Repositories;
using ActorApi.Domain.Scrapers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ActorApi.Infrastructure.BackgroundServices;

/// <summary>
/// Hosted background service that seeds the actor repository at application startup
/// by calling every registered <see cref="IActorScraperProvider"/> in sequence.
///
/// Lifecycle
/// ─────────
/// ASP.NET Core's generic host starts all <see cref="IHostedService"/> implementations
/// after the DI container is built but before it begins serving HTTP traffic (when
/// using <c>IHostApplicationLifetime</c>).  <see cref="BackgroundService.ExecuteAsync"/>
/// is invoked on a background <see cref="Task"/>, so seeding runs concurrently with
/// the startup pipeline rather than blocking it.
///
/// If you need seeding to complete *before* any request is handled, consider calling
/// <c>builder.Services.AddHostedService</c> and waiting on a <c>ManualResetEventSlim</c>
/// or <c>IHostApplicationLifetime.ApplicationStarted</c>.
///
/// Error handling strategy
/// ───────────────────────
/// • A scraper that throws is logged as an error and skipped — other providers still run.
/// • A single actor whose rank conflicts (<see cref="DuplicateRankException"/>) is
///   logged as a warning and skipped — sibling actors from the same batch still process.
/// • Any other per-actor exception is logged and skipped individually.
/// • Cancellation (host shutdown) exits the loop cleanly.
///
/// DI lifetime
/// ───────────
/// Registered as a Singleton (via <c>AddHostedService</c>).
/// Both <see cref="IActorRepository"/> and <see cref="IActorScraperProvider"/>
/// are also Singletons, so no <c>IServiceScopeFactory</c> is required.
/// </summary>
public sealed class DatabaseSeederService : BackgroundService
{
    private readonly IEnumerable<IActorScraperProvider> _providers;
    private readonly IActorRepository _repository;
    private readonly ILogger<DatabaseSeederService> _logger;

    public DatabaseSeederService(
        IEnumerable<IActorScraperProvider> providers,
        IActorRepository repository,
        ILogger<DatabaseSeederService> logger)
    {
        _providers = providers;
        _repository = repository;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "DatabaseSeederService starting. {ProviderCount} provider(s) registered.",
            _providers.Count());

        foreach (var provider in _providers)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("Seeding cancelled before processing provider '{Provider}'.",
                    provider.ProviderName);
                break;
            }

            await SeedFromProviderAsync(provider, stoppingToken);
        }

        _logger.LogInformation("DatabaseSeederService finished all providers.");
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Runs one provider's scrape and persists every returned actor,
    /// handling per-actor failures without aborting the whole batch.
    /// </summary>
    private async Task SeedFromProviderAsync(
        IActorScraperProvider provider,
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Seeding from provider '{Provider}'…", provider.ProviderName);

        IEnumerable<Domain.Entities.Actor> actors;

        // ── 1. Scrape ─────────────────────────────────────────────────────────
        try
        {
            actors = await provider.ScrapeAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning(
                "Scrape for provider '{Provider}' was cancelled.", provider.ProviderName);
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Provider '{Provider}' threw an unhandled exception during ScrapeAsync. " +
                "This provider will be skipped.",
                provider.ProviderName);
            return;
        }

        // ── 2. Persist ────────────────────────────────────────────────────────
        var (added, rankSkipped, errorSkipped) = (0, 0, 0);

        foreach (var actor in actors)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Seeding cancelled mid-batch for provider '{Provider}'.",
                    provider.ProviderName);
                break;
            }

            try
            {
                await _repository.AddAsync(actor, stoppingToken);
                added++;
            }
            catch (DuplicateRankException ex)
            {
                // Not fatal: a different actor already owns this rank slot.
                _logger.LogWarning(
                    "Rank conflict — rank {Rank} is already held by actor '{ConflictingId}'. " +
                    "Skipping '{ActorName}' (source: {Source}).",
                    ex.Rank, ex.ConflictingActorId, actor.Name, actor.Source);
                rankSkipped++;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning(
                    "AddAsync cancelled while processing actor '{ActorName}'.", actor.Name);
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error adding actor '{ActorName}' (rank {Rank}). Skipping.",
                    actor.Name, actor.Rank);
                errorSkipped++;
            }
        }

        // ── 3. Summary log ────────────────────────────────────────────────────
        _logger.LogInformation(
            "Provider '{Provider}' seeding summary — " +
            "Added: {Added} | Rank conflicts skipped: {RankSkipped} | Errors skipped: {ErrorSkipped}.",
            provider.ProviderName, added, rankSkipped, errorSkipped);
    }
}
