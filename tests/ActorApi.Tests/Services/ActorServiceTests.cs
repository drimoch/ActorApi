using ActorApi.Domain.Common;
using ActorApi.Domain.DTOs;
using ActorApi.Domain.Exceptions;
using ActorApi.Infrastructure.Repositories;
using ActorApi.Infrastructure.Services;
using Xunit;

namespace ActorApi.Tests.Services;

public sealed class ActorServiceTests
{
    private static (ActorService service, InMemoryActorRepository repo) CreateSut()
    {
        var repo = new InMemoryActorRepository();
        var service = new ActorService(repo);
        return (service, repo);
    }

    // ── UpsertActorAsync (create path) ────────────────────────────────────────

    [Fact]
    public async Task UpsertActorAsync_NoId_CreatesNewActor()
    {
        var (service, _) = CreateSut();
        var request = new UpsertActorRequest("Meryl Streep", "Bio text", "Actress", 1, "RottenTomatoes");

        var result = await service.UpsertActorAsync(null, request);

        Assert.False(string.IsNullOrWhiteSpace(result.Id));
        Assert.Equal("Meryl Streep", result.Name);
        Assert.Equal(1, result.Rank);
    }

    [Fact]
    public async Task UpsertActorAsync_NewId_CreatesNewActor()
    {
        var (service, _) = CreateSut();
        var newId = Guid.NewGuid().ToString();
        var request = new UpsertActorRequest("Al Pacino", "Bio text", "Actor", 2, "RottenTomatoes");

        var result = await service.UpsertActorAsync(newId, request);

        Assert.Equal(newId, result.Id);
        Assert.Equal("Al Pacino", result.Name);
    }

    // ── UpsertActorAsync (update path) ────────────────────────────────────────

    [Fact]
    public async Task UpsertActorAsync_ExistingId_UpdatesActor()
    {
        var (service, repo) = CreateSut();
        var actor = new ActorApi.Domain.Entities.Actor { Rank = 5, Name = "Original", Source = "Test" };
        await repo.AddAsync(actor);

        var updated = new UpsertActorRequest("Updated Name", "New bio", "Actor", 5, "Test");
        var result = await service.UpsertActorAsync(actor.Id, updated);

        Assert.Equal(actor.Id, result.Id);
        Assert.Equal("Updated Name", result.Name);
    }

    [Fact]
    public async Task UpsertActorAsync_DuplicateRank_ThrowsDuplicateRankException()
    {
        var (service, repo) = CreateSut();
        await repo.AddAsync(new ActorApi.Domain.Entities.Actor { Rank = 1, Name = "Rank 1 Actor", Source = "Test" });

        var request = new UpsertActorRequest("Another Actor", "Bio", "Actor", 1, "Test");

        await Assert.ThrowsAsync<DuplicateRankException>(
            () => service.UpsertActorAsync(null, request));
    }

    // ── GetActorsAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetActorsAsync_ReturnsProjectedListDtos()
    {
        var (service, repo) = CreateSut();
        await repo.AddAsync(new ActorApi.Domain.Entities.Actor { Rank = 1, Name = "Jack Nicholson", Source = "Test" });
        await repo.AddAsync(new ActorApi.Domain.Entities.Actor { Rank = 2, Name = "Tom Hanks", Source = "Test" });

        var result = await service.GetActorsAsync(new ActorQueryParameters());

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, dto => Assert.False(string.IsNullOrWhiteSpace(dto.Id)));
        Assert.All(result.Items, dto => Assert.False(string.IsNullOrWhiteSpace(dto.Name)));
    }

    // ── GetActorByIdAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetActorByIdAsync_ExistingId_ReturnsFullDetails()
    {
        var (service, repo) = CreateSut();
        var actor = new ActorApi.Domain.Entities.Actor
        {
            Rank = 1, Name = "Cate Blanchett", Details = "Great actress", Type = "Actress", Source = "Test"
        };
        await repo.AddAsync(actor);

        var result = await service.GetActorByIdAsync(actor.Id);

        Assert.Equal(actor.Id, result.Id);
        Assert.Equal("Cate Blanchett", result.Name);
        Assert.Equal("Great actress", result.Details);
    }

    [Fact]
    public async Task GetActorByIdAsync_NonExistentId_ThrowsActorNotFoundException()
    {
        var (service, _) = CreateSut();

        await Assert.ThrowsAsync<ActorNotFoundException>(
            () => service.GetActorByIdAsync("ghost-id"));
    }

    // ── DeleteActorAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteActorAsync_ExistingActor_ReturnsTrue()
    {
        var (service, repo) = CreateSut();
        var actor = new ActorApi.Domain.Entities.Actor { Rank = 1, Name = "To Delete", Source = "Test" };
        await repo.AddAsync(actor);

        var deleted = await service.DeleteActorAsync(actor.Id);

        Assert.True(deleted);
    }

    [Fact]
    public async Task DeleteActorAsync_NonExistentId_ReturnsFalse()
    {
        var (service, _) = CreateSut();

        var deleted = await service.DeleteActorAsync("ghost-id");

        Assert.False(deleted);
    }
}
