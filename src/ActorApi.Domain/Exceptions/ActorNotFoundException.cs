namespace ActorApi.Domain.Exceptions;

/// <summary>
/// Thrown when a repository operation targets an actor Id that does not exist.
/// </summary>
public sealed class ActorNotFoundException : Exception
{
    /// <summary>The Id that could not be located.</summary>
    public string ActorId { get; }

    public ActorNotFoundException(string actorId)
        : base($"Actor with Id '{actorId}' was not found.")
    {
        ActorId = actorId;
    }
}
