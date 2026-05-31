namespace ActorApi.Api.Models;

/// <summary>
/// Base envelope returned by every endpoint.
/// Matches the <c>Response</c> schema in the API contract.
/// </summary>
public class ApiResponse
{
    public List<ApiError>? Errors { get; set; }
    public int StatusCode { get; set; }
    public string? TraceId { get; set; }
    public bool IsSuccess { get; set; }
}

/// <summary>
/// Matches the <c>Error</c> schema in the API contract.
/// </summary>
public sealed class ApiError
{
    public string? Code { get; set; }
    public string? Message { get; set; }
    public string? AdditionalInfo { get; set; }
}
