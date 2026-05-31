using ActorApi.Domain.Common;
using ActorApi.Domain.Entities;
using ActorApi.Domain.Exceptions;
using ActorApi.Infrastructure.Repositories;
using Xunit;

namespace ActorApi.Tests.Repositories;

public sealed class InMemoryActorRepositoryTests
{
    private static InMemoryActorRepository CreateRepo() => new();

    private static Actor MakeActor(int rank, string name = "Test Actor", string id = "") =>
        new() { Id = string.IsNullOrEmpty(id) ? Guid.NewGuid().ToString() : id, Name = name, Rank = rank, Source = "Test" };

    // ── AddAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_ValidActor_ReturnsSavedActor()
    {
        var repo = CreateRepo();
        var actor = MakeActor(rank: 1, name: "Marlon Brando");

        var saved = await repo.AddAsync(actor);

        Assert.Equal(actor.Id, saved.Id);
        Assert.Equal("Marlon Brando", saved.Name);
        Assert.Equal(1, saved.Rank);
    }

    [Fact]
    public async Task AddAsync_DuplicateRank_ThrowsDuplicateRankException()
    {
        var repo = CreateRepo();
        await repo.AddAsync(MakeActor(rank: 5, name: "First Actor"));

        var ex = await Assert.ThrowsAsync<DuplicateRankException>(
            () => repo.AddAsync(MakeActor(rank: 5, name: "Second Actor")));

        Assert.Equal(5, ex.Rank);
    }

    [Fact]
    public async Task AddAsync_GeneratesId_WhenIdIsEmpty()
    {
        var repo = CreateRepo();
        var actor = new Actor { Id = string.Empty, Name = "No Id Actor", Rank = 10, Source = "Test" };

        var saved = await repo.AddAsync(actor);

        Assert.False(string.IsNullOrWhiteSpace(saved.Id));
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_SameRank_DoesNotThrow()
    {
        var repo = CreateRepo();
        var actor = MakeActor(rank: 3, name: "Original");
        await repo.AddAsync(actor);

        var updated = actor with { Name = "Updated" };
        var result = await repo.UpdateAsync(updated);

        Assert.Equal("Updated", result.Name);
        Assert.Equal(3, result.Rank);
    }

    [Fact]
    public async Task UpdateAsync_RankTakenByOtherActor_ThrowsDuplicateRankException()
    {
        var repo = CreateRepo();
        var actorA = MakeActor(rank: 1, name: "Actor A");
        var actorB = MakeActor(rank: 2, name: "Actor B");
        await repo.AddAsync(actorA);
        await repo.AddAsync(actorB);

        var conflict = actorB with { Rank = 1 };

        await Assert.ThrowsAsync<DuplicateRankException>(
            () => repo.UpdateAsync(conflict));
    }

    [Fact]
    public async Task UpdateAsync_NonExistentId_ThrowsActorNotFoundException()
    {
        var repo = CreateRepo();

        await Assert.ThrowsAsync<ActorNotFoundException>(
            () => repo.UpdateAsync(MakeActor(rank: 99, id: "ghost-id")));
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_Pagination_ReturnsCorrectSlice()
    {
        var repo = CreateRepo();
        for (var i = 1; i <= 10; i++)
            await repo.AddAsync(MakeActor(rank: i, name: $"Actor {i}"));

        var query = new ActorQueryParameters { Skip = 3, Take = 4 };
        var result = await repo.GetAllAsync(query);

        Assert.Equal(10, result.TotalCount);
        Assert.Equal(4, result.Items.Count);
        Assert.Equal(4, result.Items[0].Rank);
        Assert.Equal(7, result.Items[3].Rank);
    }

    [Fact]
    public async Task GetAllAsync_NameFilter_ReturnsonlyMatchingActors()
    {
        var repo = CreateRepo();
        await repo.AddAsync(MakeActor(rank: 1, name: "Audrey Hepburn"));
        await repo.AddAsync(MakeActor(rank: 2, name: "Katharine Hepburn"));
        await repo.AddAsync(MakeActor(rank: 3, name: "Tom Hanks"));

        var query = new ActorQueryParameters { Name = "hepburn" };
        var result = await repo.GetAllAsync(query);

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, a => Assert.Contains("Hepburn", a.Name, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetAllAsync_RankRangeFilter_ReturnsActorsInRange()
    {
        var repo = CreateRepo();
        for (var i = 1; i <= 20; i++)
            await repo.AddAsync(MakeActor(rank: i));

        var query = new ActorQueryParameters { MinRank = 5, MaxRank = 10 };
        var result = await repo.GetAllAsync(query);

        Assert.Equal(6, result.TotalCount);
        Assert.All(result.Items, a => Assert.InRange(a.Rank, 5, 10));
    }

    [Fact]
    public async Task GetAllAsync_SourceFilter_ReturnsOnlyMatchingSource()
    {
        var repo = CreateRepo();
        await repo.AddAsync(new Actor { Rank = 1, Name = "IMDB Actor", Source = "IMDB" });
        await repo.AddAsync(new Actor { Rank = 2, Name = "RT Actor", Source = "RottenTomatoes" });

        var query = new ActorQueryParameters { Source = "rottentomatoes" };
        var result = await repo.GetAllAsync(query);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("RT Actor", result.Items[0].Name);
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingActor_ReturnsTrueAndRemoves()
    {
        var repo = CreateRepo();
        var actor = MakeActor(rank: 1);
        await repo.AddAsync(actor);

        var deleted = await repo.DeleteAsync(actor.Id);

        Assert.True(deleted);
        Assert.Null(await repo.GetByIdAsync(actor.Id));
    }

    [Fact]
    public async Task DeleteAsync_NonExistentId_ReturnsFalse()
    {
        var repo = CreateRepo();

        var deleted = await repo.DeleteAsync("does-not-exist");

        Assert.False(deleted);
    }
}
