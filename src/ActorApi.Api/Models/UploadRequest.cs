namespace ActorApi.Api.Models;

/// <summary>
/// Payload for submitting the assignment to the Splitit sandbox.
/// Matches the <c>UploadRequest</c> schema in the Splitit API contract.
/// </summary>
public sealed record UploadRequest(string GitHubUrl, string Email);
