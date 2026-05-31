using System.Net.Http.Headers;
using System.Text.Json;
using ActorApi.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace ActorApi.Api.Controllers;

/// <summary>
/// Handles assignment submission: obtains a Splitit OAuth token via client-credentials,
/// then forwards the GitHub URL and email to the Splitit sandbox upload endpoint.
/// </summary>
[ApiController]
[Route("api/v1/actors")]
[Produces("application/json")]
public sealed class UploadController : ControllerBase
{
    // ── Splitit integration constants ─────────────────────────────────────────

    private const string SplititTokenUrl  = "https://id.sandbox.splitit.com/connect/token";
    private const string SplititUploadUrl = "https://jobs-assignment.sandbox.splitit.com/api/v1/actors";
    private const string ClientId         = "SplititJobAssignment";
    private const string ClientSecret     = "kH1kyMSQ3ZB21qkUS1TtsHU24XnzPVQdN9kC0BinCCIRpaZCJW";
    private const string Scope            = "job.assignment.api";
    private const string HttpClientName   = "Splitit";

    // ── Fields ────────────────────────────────────────────────────────────────

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UploadController> _logger;

    // ── Constructor ───────────────────────────────────────────────────────────

    public UploadController(IHttpClientFactory httpClientFactory, ILogger<UploadController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    // ── Endpoint ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Submits the assignment by forwarding <paramref name="request"/> to the Splitit sandbox.
    /// Internally acquires a client-credentials token from the Splitit identity server first.
    /// </summary>
    [HttpPost("upload")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Upload(
        [FromBody] UploadRequest request,
        CancellationToken cancellationToken = default)
    {
        // ── Step 1: obtain access token from Splitit identity server ──────────
        var accessToken = await GetAccessTokenAsync(cancellationToken);

        if (accessToken is null)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = StatusCodes.Status500InternalServerError,
                TraceId    = HttpContext.TraceIdentifier,
                Errors     =
                [
                    new ApiError
                    {
                        Code    = "TOKEN_ACQUISITION_FAILED",
                        Message = "Failed to obtain an access token from the Splitit Identity Server."
                    }
                ]
            });
        }

        // ── Step 2: forward the upload request to the Splitit sandbox API ─────
        var client = _httpClientFactory.CreateClient(HttpClientName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var uploadPayload = JsonContent.Create(new { request.GitHubUrl, request.Email });
        HttpResponseMessage uploadResponse;

        try
        {
            uploadResponse = await client.PostAsync(SplititUploadUrl, uploadPayload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Network error reaching Splitit Upload API at {Url}", SplititUploadUrl);

            return StatusCode(StatusCodes.Status500InternalServerError, new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = StatusCodes.Status500InternalServerError,
                TraceId    = HttpContext.TraceIdentifier,
                Errors     =
                [
                    new ApiError
                    {
                        Code           = "UPLOAD_NETWORK_ERROR",
                        Message        = "Could not reach the Splitit Upload API.",
                        AdditionalInfo = ex.Message
                    }
                ]
            });
        }

        var responseBody = await uploadResponse.Content.ReadAsStringAsync(cancellationToken);

        if (!uploadResponse.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Splitit Upload API responded {StatusCode}: {Body}",
                (int)uploadResponse.StatusCode, responseBody);

            return StatusCode((int)uploadResponse.StatusCode, new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = (int)uploadResponse.StatusCode,
                TraceId    = HttpContext.TraceIdentifier,
                Errors     =
                [
                    new ApiError
                    {
                        Code           = "UPLOAD_API_ERROR",
                        Message        = "The Splitit Upload API returned an error.",
                        AdditionalInfo = responseBody
                    }
                ]
            });
        }

        // Return Splitit's response body as-is on success.
        return Content(responseBody, "application/json");
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Executes the OAuth2 client-credentials flow against the Splitit identity server
    /// and returns the raw <c>access_token</c>, or <c>null</c> on failure.
    /// </summary>
    private async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);

        var formData = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("grant_type",    "client_credentials"),
            new KeyValuePair<string, string>("scope",         Scope),
            new KeyValuePair<string, string>("client_id",     ClientId),
            new KeyValuePair<string, string>("client_secret", ClientSecret)
        ]);

        try
        {
            var response = await client.PostAsync(SplititTokenUrl, formData, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Splitit Identity Server returned {StatusCode} for token request.",
                    (int)response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);

            return doc.RootElement.GetProperty("access_token").GetString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during token acquisition from {Url}", SplititTokenUrl);
            return null;
        }
    }
}
