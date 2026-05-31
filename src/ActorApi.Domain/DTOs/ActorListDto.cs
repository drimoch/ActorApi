namespace ActorApi.Domain.DTOs;

/// <summary>
/// Lightweight projection returned by the list endpoint.
/// Contains only Id and Name to keep list payloads small.
/// </summary>
public sealed record ActorListDto(string Id, string Name);
