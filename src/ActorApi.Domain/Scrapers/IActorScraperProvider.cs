using ActorApi.Domain.Entities;

namespace ActorApi.Domain.Scrapers;

/// <summary>
/// Strategy pattern port: defines the contract every data-source scraper must implement.
///
/// Each concrete implementation (e.g. <c>ImdbScraperProvider</c>, <c>TmdbScraperProvider</c>)
/// is an independent "strategy" that knows how to talk to one external source and return a
/// normalised collection of <see cref="Actor"/> objects.  New providers can be added without
/// touching any existing code — just implement this interface and register it in DI.
///
/// Placement in the Domain project keeps the interface dependency-free: Infrastructure
/// classes implement it; the Application / API layers depend only on this abstraction.
/// </summary>
public interface IActorScraperProvider
{
    /// <summary>
    /// Human-readable identifier for this provider (e.g. "IMDB", "TMDB").
    /// Used in log messages and to tag the <see cref="Actor.Source"/> field.
    /// </summary>
    string ProviderName { get; }

    /// <summary>
    /// Fetches raw data from the external source and returns it as a
    /// collection of normalised <see cref="Actor"/> domain objects.
    /// </summary>
    /// <param name="cancellationToken">
    /// Propagated from the host / HTTP request pipeline so long-running
    /// network calls are aborted cleanly on shutdown.
    /// </param>
    /// <returns>
    /// Zero or more actors scraped from the source.
    /// Implementations should return an empty enumerable (not throw) when the
    /// source is unreachable — higher-level callers decide how to handle partial failures.
    /// </returns>
    Task<IEnumerable<Actor>> ScrapeAsync(CancellationToken cancellationToken = default);
}
