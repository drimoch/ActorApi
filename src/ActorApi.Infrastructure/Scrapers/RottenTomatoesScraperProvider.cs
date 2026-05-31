using ActorApi.Domain.Entities;
using ActorApi.Domain.Scrapers;

namespace ActorApi.Infrastructure.Scrapers;

/// <summary>
/// Concrete Strategy: simulates a Rotten Tomatoes data source by returning a
/// curated set of well-known actors that appear on Rotten Tomatoes' greatest-actors lists.
///
/// In a real implementation this class would use <see cref="System.Net.Http.HttpClient"/>
/// (or Playwright) to scrape https://www.rottentomatoes.com/. The provider is included
/// here to satisfy the multi-provider architecture requirement and to demonstrate that
/// adding a new source requires only implementing <see cref="IActorScraperProvider"/>
/// and registering it in DI — no changes to existing code.
///
/// Ranks are intentionally offset (101–110) so that seeded actors from different
/// providers do not collide with the IMDB list (ranks 1–100).
/// </summary>
public sealed class RottenTomatoesScraperProvider : IActorScraperProvider
{
    private const string ActorSource = "RottenTomatoes";

    /// <inheritdoc />
    public string ProviderName => ActorSource;

    /// <inheritdoc />
    public Task<IEnumerable<Actor>> ScrapeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<Actor> actors =
        [
            new Actor
            {
                Rank    = 101,
                Name    = "Meryl Streep",
                Type    = "Actress",
                Details = "Meryl Streep is widely regarded as the greatest living actress. " +
                          "With a record 21 Academy Award nominations and three wins, her range " +
                          "spans drama, comedy, and musical theatre.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 102,
                Name    = "Al Pacino",
                Type    = "Actor",
                Details = "Al Pacino is known for his intense performances in crime dramas and " +
                          "character studies. His roles in The Godfather trilogy, Scarface, and " +
                          "Dog Day Afternoon defined a generation of American cinema.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 103,
                Name    = "Cate Blanchett",
                Type    = "Actress",
                Details = "Cate Blanchett is an Australian actress celebrated for her extraordinary " +
                          "versatility. A two-time Oscar winner, she has starred in everything from " +
                          "historical epics to fantasy blockbusters.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 104,
                Name    = "Daniel Day-Lewis",
                Type    = "Actor",
                Details = "Daniel Day-Lewis is the only actor to have won three Academy Awards for " +
                          "Best Actor. Known for his method approach, he fully immersed himself in " +
                          "roles across films like There Will Be Blood and Lincoln.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 105,
                Name    = "Denzel Washington",
                Type    = "Actor",
                Details = "Denzel Washington is one of Hollywood's most commanding presences. " +
                          "A two-time Oscar winner, he is celebrated for his powerful portrayals " +
                          "in Training Day, Malcolm X, and Fences.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 106,
                Name    = "Katharine Hepburn",
                Type    = "Actress",
                Details = "Katharine Hepburn holds the record for the most Academy Award wins for " +
                          "Best Actress with four. Her independent spirit and strong screen presence " +
                          "made her an icon of Hollywood's Golden Age.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 107,
                Name    = "Jack Nicholson",
                Type    = "Actor",
                Details = "Jack Nicholson is one of the most celebrated actors in film history, " +
                          "with three Academy Award wins. His memorable performances in One Flew " +
                          "Over the Cuckoo's Nest, Chinatown, and The Shining are iconic.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 108,
                Name    = "Audrey Hepburn",
                Type    = "Actress",
                Details = "Audrey Hepburn was a British actress and humanitarian who became a " +
                          "cultural icon of the 1950s and 60s. Her roles in Roman Holiday, " +
                          "Breakfast at Tiffany's, and My Fair Lady brought her worldwide acclaim.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 109,
                Name    = "Tom Hanks",
                Type    = "Actor",
                Details = "Tom Hanks is one of the most beloved actors in American cinema, known " +
                          "for his everyman appeal and extraordinary range. His back-to-back Oscar " +
                          "wins for Philadelphia and Forrest Gump remain a unique achievement.",
                Source  = ActorSource
            },
            new Actor
            {
                Rank    = 110,
                Name    = "Bette Davis",
                Type    = "Actress",
                Details = "Bette Davis was one of the greatest actresses in Hollywood history, " +
                          "winning two Academy Awards for Best Actress. She was known for her " +
                          "intense, naturalistic performances in All About Eve and Whatever Happened to Baby Jane?",
                Source  = ActorSource
            }
        ];

        return Task.FromResult(actors);
    }
}
