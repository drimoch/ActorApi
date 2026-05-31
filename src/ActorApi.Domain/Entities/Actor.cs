namespace ActorApi.Domain.Entities;

/// <summary>
/// Core domain entity representing an actor in the system.
/// Declared as a record so that value equality, non-destructive mutation (with-expressions),
/// and immutability come for free without boilerplate.
/// </summary>
public sealed record Actor
{
    /// <summary>
    /// Unique identifier. Defaults to a new Guid so a caller can create
    /// <c>new Actor { Name = "...", Rank = 1, ... }</c> without supplying an Id.
    /// </summary>
    public string Id { get; init; } = Guid.NewGuid().ToString();

    /// <summary>Display name of the actor.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Free-text description or biography.</summary>
    public string Details { get; init; } = string.Empty;

    /// <summary>Category / type classification (e.g. "Lead", "Supporting").</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// Numeric rank. Must be unique across all actors in the store.
    /// The repository enforces this invariant and throws
    /// <see cref="ActorApi.Domain.Exceptions.DuplicateRankException"/> on conflict.
    /// </summary>
    public int Rank { get; init; }

    /// <summary>Origin / provider of the actor record (e.g. "IMDb", "TMDB").</summary>
    public string Source { get; init; } = string.Empty;
}
