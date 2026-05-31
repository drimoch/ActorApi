namespace ActorApi.Domain.DTOs;

/// <summary>
/// Full actor projection returned by single-item endpoints.
/// Matches the <c>ActorModel</c> schema defined in the API contract.
/// </summary>
public sealed record ActorDetailsDto(
    string Id,
    string Name,
    string Details,
    string Type,
    int Rank,
    string Source);
