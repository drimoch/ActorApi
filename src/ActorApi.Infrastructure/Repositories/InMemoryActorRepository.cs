using System.Collections.Concurrent;
using ActorApi.Domain.Common;
using ActorApi.Domain.Entities;
using ActorApi.Domain.Exceptions;
using ActorApi.Domain.Repositories;

namespace ActorApi.Infrastructure.Repositories;

/// <summary>
/// Thread-safe, in-memory implementation of <see cref="IActorRepository"/>.
///
/// Thread-safety strategy
/// ──────────────────────
/// <see cref="ConcurrentDictionary{TKey,TValue}"/> makes individual reads and key-existence
/// checks lock-free, but a "check-then-act" sequence (e.g. verify rank is unique, then insert)
/// is not atomic on its own.  A dedicated <c>_rankLock</c> object serialises the Add/Update
/// paths so the rank-uniqueness invariant is never violated under concurrent writes.
///
/// Read operations (<see cref="GetAllAsync"/>, <see cref="GetByIdAsync"/>) take a
/// point-in-time snapshot from the dictionary's value collection and do NOT acquire
/// the rank lock, keeping them fully non-blocking.
/// </summary>
public sealed class InMemoryActorRepository : IActorRepository
{
    // ── Backing store ─────────────────────────────────────────────────────────

    /// <summary>Case-insensitive key lookup so "abc" and "ABC" identify the same actor.</summary>
    private readonly ConcurrentDictionary<string, Actor> _store =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Serialises the rank-uniqueness check + write pair in <see cref="AddAsync"/>
    /// and <see cref="UpdateAsync"/>.  Reads do not acquire this lock.
    /// </summary>
    private readonly object _rankLock = new();

    // ── IActorRepository ─────────────────────────────────────────────────────

    /// <inheritdoc />
    public Task<PagedResult<Actor>> GetAllAsync(
        ActorQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Take a snapshot of current values — safe on ConcurrentDictionary.
        IEnumerable<Actor> working = _store.Values;

        // ── Apply filters ────────────────────────────────────────────────────

        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            working = working.Where(a =>
                a.Name.Contains(query.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (query.MinRank.HasValue)
        {
            working = working.Where(a => a.Rank >= query.MinRank.Value);
        }

        if (query.MaxRank.HasValue)
        {
            working = working.Where(a => a.Rank <= query.MaxRank.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Source))
        {
            working = working.Where(a =>
                a.Source.Equals(query.Source.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        // ── Materialise, sort, then paginate ─────────────────────────────────
        // Sorting by Rank gives stable, predictable ordering for pagination.
        var sorted = working.OrderBy(a => a.Rank).ToList();
        var totalCount = sorted.Count;

        var page = sorted
            .Skip(query.Skip)
            .Take(query.Take)
            .ToList();

        return Task.FromResult(new PagedResult<Actor>
        {
            Items = page,
            TotalCount = totalCount,
            Skip = query.Skip,
            Take = query.Take
        });
    }

    /// <inheritdoc />
    public Task<Actor?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _store.TryGetValue(id, out var actor);
        return Task.FromResult<Actor?>(actor);
    }

    /// <inheritdoc />
    /// <remarks>
    /// If the supplied actor's <see cref="Actor.Id"/> is null or whitespace a new
    /// <see cref="Guid"/> is generated so callers don't have to pre-assign one.
    /// The rank-uniqueness check and the dictionary insertion are performed inside
    /// a single <c>lock</c> to prevent a TOCTOU race under concurrent requests.
    /// </remarks>
    public Task<Actor> AddAsync(Actor actor, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Ensure the actor has a valid Id before entering the lock.
        var toStore = string.IsNullOrWhiteSpace(actor.Id)
            ? actor with { Id = Guid.NewGuid().ToString() }
            : actor;

        lock (_rankLock)
        {
            // Guard: rank must be unique across the entire store.
            var rankConflict = FindByRank(toStore.Rank, excludeId: null);
            if (rankConflict is not null)
                throw new DuplicateRankException(toStore.Rank, rankConflict.Id);

            // Guard: Id collision (defensive; callers should not reuse Ids).
            if (!_store.TryAdd(toStore.Id, toStore))
                throw new InvalidOperationException(
                    $"An actor with Id '{toStore.Id}' already exists.");
        }

        return Task.FromResult(toStore);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The actor's <see cref="Actor.Id"/> identifies the record to replace.
    /// If no record exists a <see cref="ActorNotFoundException"/> is thrown rather
    /// than silently inserting a new record (use <see cref="AddAsync"/> for that).
    /// </remarks>
    public Task<Actor> UpdateAsync(Actor actor, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_rankLock)
        {
            // Guard: actor must already exist.
            if (!_store.ContainsKey(actor.Id))
                throw new ActorNotFoundException(actor.Id);

            // Guard: rank must be unique, but an actor is allowed to keep its own rank.
            var rankConflict = FindByRank(actor.Rank, excludeId: actor.Id);
            if (rankConflict is not null)
                throw new DuplicateRankException(actor.Rank, rankConflict.Id);

            // Full replacement — record immutability keeps the old snapshot intact
            // if any concurrent reader holds a reference to it.
            _store[actor.Id] = actor;
        }

        return Task.FromResult(actor);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var removed = _store.TryRemove(id, out _);
        return Task.FromResult(removed);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Searches the store for any actor with the given <paramref name="rank"/>,
    /// optionally skipping one Id (used by <see cref="UpdateAsync"/> to allow an
    /// actor to retain its current rank).
    /// </summary>
    /// <param name="rank">The rank value to look for.</param>
    /// <param name="excludeId">
    /// When non-null, an actor with this Id is not considered a conflict.
    /// Pass <c>null</c> to check against all actors (used by <see cref="AddAsync"/>).
    /// </param>
    /// <returns>The conflicting actor, or <c>null</c> if the rank is free.</returns>
    private Actor? FindByRank(int rank, string? excludeId) =>
        _store.Values.FirstOrDefault(a =>
            a.Rank == rank &&
            (excludeId is null || !a.Id.Equals(excludeId, StringComparison.OrdinalIgnoreCase)));
}
