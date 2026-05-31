using ActorApi.Domain.DTOs;

namespace ActorApi.Api.Models;

/// <summary>
/// 200 OK envelope for the list endpoint.
/// Matches the <c>ActorsResponse</c> schema in the API contract.
/// </summary>
public sealed class ActorsApiResponse : ApiResponse
{
    public required IReadOnlyList<ActorListDto> Actors { get; init; }

    /// <summary>Total number of actors matching the applied filters (before pagination).</summary>
    public int TotalCount { get; init; }

    /// <summary>True when a subsequent page of results exists.</summary>
    public bool HasNextPage { get; init; }

    /// <summary>True when this is not the first page.</summary>
    public bool HasPreviousPage { get; init; }

    /// <summary>Current 1-based page number.</summary>
    public int CurrentPage { get; init; }
}
