using ActorApi.Domain.Common;
using ActorApi.Domain.Entities;
using ActorApi.Domain.Exceptions;

namespace ActorApi.Domain.Repositories;

/// <summary>
/// Defines the contract for actor persistence operations.
/// All methods are asynchronous and honour <see cref="CancellationToken"/>
/// so they compose cleanly with ASP.NET Core's request cancellation.
/// </summary>
public interface IActorRepository
{
    /// <summary>
    /// Returns a paginated, optionally filtered list of actors ordered by <see cref="Actor.Rank"/> ascending.
    /// </summary>
    /// <param name="query">Pagination (Skip/Take) and filter criteria.</param>
    /// <param name="cancellationToken">Propagated cancellation signal.</param>
    /// <returns>
    /// A <see cref="PagedResult{Actor}"/> containing the current page plus total-count metadata.
    /// </returns>
    Task<PagedResult<Actor>> GetAllAsync(
        ActorQueryParameters query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single actor by its unique identifier.
    /// </summary>
    /// <param name="id">The actor's Id.</param>
    /// <param name="cancellationToken">Propagated cancellation signal.</param>
    /// <returns>The matching <see cref="Actor"/>, or <c>null</c> if not found.</returns>
    Task<Actor?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists a new actor.
    /// If <paramref name="actor"/>'s Id is empty the implementation will assign a new Guid.
    /// </summary>
    /// <param name="actor">The actor to add.</param>
    /// <param name="cancellationToken">Propagated cancellation signal.</param>
    /// <returns>The stored actor (with its final Id set).</returns>
    /// <exception cref="DuplicateRankException">
    /// Thrown when another actor already holds the same <see cref="Actor.Rank"/>.
    /// </exception>
    Task<Actor> AddAsync(Actor actor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces an existing actor's data in full.
    /// The <see cref="Actor.Id"/> on <paramref name="actor"/> identifies which record to update.
    /// </summary>
    /// <param name="actor">Actor object carrying the new state.</param>
    /// <param name="cancellationToken">Propagated cancellation signal.</param>
    /// <returns>The updated <see cref="Actor"/>.</returns>
    /// <exception cref="ActorNotFoundException">Thrown when no actor with that Id exists.</exception>
    /// <exception cref="DuplicateRankException">
    /// Thrown when a *different* actor already holds the same <see cref="Actor.Rank"/>.
    /// </exception>
    Task<Actor> UpdateAsync(Actor actor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes an actor from the store.
    /// </summary>
    /// <param name="id">The Id of the actor to delete.</param>
    /// <param name="cancellationToken">Propagated cancellation signal.</param>
    /// <returns><c>true</c> if the actor was found and removed; <c>false</c> if it did not exist.</returns>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
