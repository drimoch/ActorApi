namespace ActorApi.Domain.Exceptions;

/// <summary>
/// Thrown when an Add or Update operation would result in two actors
/// sharing the same <see cref="Entities.Actor.Rank"/> value.
/// </summary>
public sealed class DuplicateRankException : Exception
{
    /// <summary>The rank value that caused the conflict.</summary>
    public int Rank { get; }

    /// <summary>The Id of the actor that already holds this rank.</summary>
    public string ConflictingActorId { get; }

    public DuplicateRankException(int rank, string conflictingActorId)
        : base($"Rank {rank} is already assigned to actor '{conflictingActorId}'. " +
               $"Each actor must have a unique rank.")
    {
        Rank = rank;
        ConflictingActorId = conflictingActorId;
    }
}
