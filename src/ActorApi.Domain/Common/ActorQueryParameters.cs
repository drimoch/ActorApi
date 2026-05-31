using System.ComponentModel.DataAnnotations;

namespace ActorApi.Domain.Common;

/// <summary>
/// Encapsulates all filter and pagination options accepted by
/// <see cref="Repositories.IActorRepository.GetAllAsync"/>.
/// Using a dedicated value-object keeps the interface signature stable
/// when new filter dimensions are added later.
/// </summary>
public sealed record ActorQueryParameters
{
    // ── Pagination ────────────────────────────────────────────────────────────

    /// <summary>Number of records to skip (zero-based offset).</summary>
    [Range(0, int.MaxValue)]
    public int Skip { get; init; } = 0;

    /// <summary>Maximum number of records to return. Capped at 100 to prevent oversized payloads.</summary>
    [Range(1, 100)]
    public int Take { get; init; } = 20;

    // ── Filters ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Optional case-insensitive partial match on <see cref="Entities.Actor.Name"/>.
    /// Null or whitespace means "no name filter".
    /// </summary>
    public string? Name { get; init; }

    /// <summary>Inclusive lower bound on <see cref="Entities.Actor.Rank"/>.</summary>
    public int? MinRank { get; init; }

    /// <summary>Inclusive upper bound on <see cref="Entities.Actor.Rank"/>.</summary>
    public int? MaxRank { get; init; }

    /// <summary>
    /// Optional exact (case-insensitive) match on <see cref="Entities.Actor.Source"/>.
    /// Null or whitespace means "all sources".
    /// </summary>
    public string? Source { get; init; }
}
