using ActorApi.Domain.DTOs;

namespace ActorApi.Api.Models;

/// <summary>
/// 200 OK envelope for single-actor endpoints.
/// Matches the <c>ActorResponse</c> schema in the API contract.
/// </summary>
public sealed class ActorApiResponse : ApiResponse
{
    public required ActorDetailsDto Actor { get; init; }
}
