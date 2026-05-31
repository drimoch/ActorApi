using ActorApi.Api.Models;
using ActorApi.Domain.Common;
using ActorApi.Domain.DTOs;
using ActorApi.Domain.Exceptions;
using ActorApi.Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActorApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/actors")]
[Produces("application/json")]
public sealed class ActorsController : ControllerBase
{
    private readonly IActorService _actorService;

    public ActorsController(IActorService actorService)
    {
        _actorService = actorService;
    }

    /// <summary>Returns a filtered, paginated list of actors (Id and Name only).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ActorsApiResponse),  StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetActors(
        [FromHeader(Name = "skip")]  int skip = 0,
        [FromHeader(Name = "take")]  int take = 20,
        [FromQuery] string? actorName = null,
        [FromQuery] int?    minRank   = null,
        [FromQuery] int?    maxRank   = null,
        [FromQuery] string? provider  = null,
        CancellationToken cancellationToken = default)
    {
        var query = new ActorQueryParameters
        {
            Skip    = skip,
            Take    = take,
            Name    = actorName,
            MinRank = minRank,
            MaxRank = maxRank,
            Source  = provider
        };

        var result = await _actorService.GetActorsAsync(query, cancellationToken);

        return Ok(new ActorsApiResponse
        {
            Actors          = result.Items,
            TotalCount      = result.TotalCount,
            HasNextPage     = result.HasNextPage,
            HasPreviousPage = result.HasPreviousPage,
            CurrentPage     = result.CurrentPage,
            IsSuccess       = true,
            StatusCode      = StatusCodes.Status200OK,
            TraceId         = HttpContext.TraceIdentifier
        });
    }

    /// <summary>Returns the full details of a single actor by Id.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ActorApiResponse),   StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetActorById(
        string id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var actor = await _actorService.GetActorByIdAsync(id, cancellationToken);

            return Ok(new ActorApiResponse
            {
                Actor      = actor,
                IsSuccess  = true,
                StatusCode = StatusCodes.Status200OK,
                TraceId    = HttpContext.TraceIdentifier
            });
        }
        catch (ActorNotFoundException ex)
        {
            return NotFound(new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = StatusCodes.Status404NotFound,
                TraceId    = HttpContext.TraceIdentifier,
                Errors     = [new ApiError { Message = ex.Message }]
            });
        }
    }

    /// <summary>
    /// Creates or fully replaces an actor.
    /// When <paramref name="id"/> is supplied and exists the actor is updated;
    /// when it does not exist (or id is omitted) a new actor is created.
    /// </summary>
    [HttpPost("{id?}")]
    [ProducesResponseType(typeof(ActorApiResponse),   StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Upsert(
        [FromBody] UpsertActorRequest request,
        string? id = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var actor = await _actorService.UpsertActorAsync(id, request, cancellationToken);

            return Ok(new ActorApiResponse
            {
                Actor      = actor,
                IsSuccess  = true,
                StatusCode = StatusCodes.Status200OK,
                TraceId    = HttpContext.TraceIdentifier
            });
        }
        catch (DuplicateRankException ex)
        {
            return BadRequest(new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = StatusCodes.Status400BadRequest,
                TraceId    = HttpContext.TraceIdentifier,
                Errors     = [new ApiError { Code = "DUPLICATE_RANK", Message = ex.Message }]
            });
        }
    }

    /// <summary>Permanently deletes an actor by Id.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse),        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteActor(
        string id,
        CancellationToken cancellationToken = default)
    {
        var deleted = await _actorService.DeleteActorAsync(id, cancellationToken);

        if (!deleted)
            return NotFound(new ApiResponse
            {
                IsSuccess  = false,
                StatusCode = StatusCodes.Status404NotFound,
                TraceId    = HttpContext.TraceIdentifier,
                Errors     = [new ApiError { Message = $"Actor with Id '{id}' was not found." }]
            });

        return Ok(new ApiResponse
        {
            IsSuccess  = true,
            StatusCode = StatusCodes.Status200OK,
            TraceId    = HttpContext.TraceIdentifier
        });
    }
}
