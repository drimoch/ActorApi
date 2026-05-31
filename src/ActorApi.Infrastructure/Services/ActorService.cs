using ActorApi.Domain.Common;
using ActorApi.Domain.DTOs;
using ActorApi.Domain.Entities;
using ActorApi.Domain.Exceptions;
using ActorApi.Domain.Repositories;
using ActorApi.Domain.Services;

namespace ActorApi.Infrastructure.Services;

public sealed class ActorService : IActorService
{
    private readonly IActorRepository _repository;

    public ActorService(IActorRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<PagedResult<ActorListDto>> GetActorsAsync(
        ActorQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var paged = await _repository.GetAllAsync(query, cancellationToken);

        return new PagedResult<ActorListDto>
        {
            Items      = paged.Items.Select(a => new ActorListDto(a.Id, a.Name)).ToList(),
            TotalCount = paged.TotalCount,
            Skip       = paged.Skip,
            Take       = paged.Take
        };
    }

    /// <inheritdoc />
    public async Task<ActorDetailsDto> GetActorByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var actor = await _repository.GetByIdAsync(id, cancellationToken);

        if (actor is null)
            throw new ActorNotFoundException(id);

        return ToDetailsDto(actor);
    }

    /// <inheritdoc />
    public async Task<ActorDetailsDto> UpsertActorAsync(
        string? id,
        UpsertActorRequest request,
        CancellationToken cancellationToken = default)
    {
        Actor result;

        if (!string.IsNullOrWhiteSpace(id))
        {
            var actor = new Actor
            {
                Id      = id,
                Name    = request.Name,
                Details = request.Details,
                Type    = request.Type,
                Rank    = request.Rank,
                Source  = request.Source
            };

            var existing = await _repository.GetByIdAsync(id, cancellationToken);

            result = existing is not null
                ? await _repository.UpdateAsync(actor, cancellationToken)
                : await _repository.AddAsync(actor, cancellationToken);
        }
        else
        {
            var actor = new Actor
            {
                Name    = request.Name,
                Details = request.Details,
                Type    = request.Type,
                Rank    = request.Rank,
                Source  = request.Source
            };

            result = await _repository.AddAsync(actor, cancellationToken);
        }

        return ToDetailsDto(result);
    }

    /// <inheritdoc />
    public Task<bool> DeleteActorAsync(
        string id,
        CancellationToken cancellationToken = default)
        => _repository.DeleteAsync(id, cancellationToken);

    // ── Private helpers ───────────────────────────────────────────────────────

    private static ActorDetailsDto ToDetailsDto(Actor a) =>
        new(a.Id, a.Name, a.Details, a.Type, a.Rank, a.Source);
}
