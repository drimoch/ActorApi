using ActorApi.Domain.Common;
using ActorApi.Domain.DTOs;
using ActorApi.Domain.Exceptions;

namespace ActorApi.Domain.Services;

/// <summary>
/// Application service contract for actor operations.
/// Sits between the API layer and the repository, handling DTO mapping
/// and orchestrating domain rules.
/// </summary>
public interface IActorService
{
    /// <summary>
    /// Returns a paginated, filtered list of actors projected to <see cref="ActorListDto"/>
    /// (Id and Name only).
    /// </summary>
    Task<PagedResult<ActorListDto>> GetActorsAsync(
        ActorQueryParameters query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the full details for a single actor.
    /// </summary>
    /// <exception cref="ActorNotFoundException">Thrown when no actor with <paramref name="id"/> exists.</exception>
    Task<ActorDetailsDto> GetActorByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates or fully replaces an actor.
    /// When <paramref name="id"/> is provided and the actor exists it is updated;
    /// when it does not exist (or <paramref name="id"/> is null) a new actor is created.
    /// </summary>
    /// <exception cref="DuplicateRankException">Thrown when another actor already holds the same rank.</exception>
    Task<ActorDetailsDto> UpsertActorAsync(
        string? id,
        UpsertActorRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an actor by Id.
    /// </summary>
    /// <returns><c>true</c> if the actor was found and deleted; <c>false</c> if it did not exist.</returns>
    Task<bool> DeleteActorAsync(
        string id,
        CancellationToken cancellationToken = default);
}
