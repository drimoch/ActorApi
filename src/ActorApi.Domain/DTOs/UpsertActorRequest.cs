using System.ComponentModel.DataAnnotations;

namespace ActorApi.Domain.DTOs;

/// <summary>
/// Inbound payload for create/update operations.
/// Matches the <c>UpsertRequest</c> schema defined in the API contract.
/// </summary>
public sealed record UpsertActorRequest(
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 200 characters.")]
    string Name,

    string Details,

    string Type,

    [Range(1, int.MaxValue, ErrorMessage = "Rank must be a positive integer (≥ 1).")]
    int Rank,

    [StringLength(100, ErrorMessage = "Source must not exceed 100 characters.")]
    string Source);
