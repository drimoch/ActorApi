namespace ActorApi.Domain.Common;

/// <summary>
/// Generic wrapper returned by paginated repository queries.
/// Carries the page of items together with the metadata needed by callers
/// to build Link headers or calculate page counts.
/// </summary>
/// <typeparam name="T">The type of each item in the page.</typeparam>
public sealed record PagedResult<T>
{
    /// <summary>The current page of results, ordered by Rank ascending.</summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>Total number of records that matched the filter (before pagination).</summary>
    public int TotalCount { get; init; }

    /// <summary>The skip value used to produce this page.</summary>
    public int Skip { get; init; }

    /// <summary>The take value used to produce this page.</summary>
    public int Take { get; init; }

    /// <summary>Convenience flag: true when a subsequent page exists.</summary>
    public bool HasNextPage => Skip + Take < TotalCount;

    /// <summary>Convenience flag: true when this is not the first page.</summary>
    public bool HasPreviousPage => Skip > 0;

    /// <summary>Current page number (1-based).</summary>
    public int CurrentPage => Take > 0 ? (Skip / Take) + 1 : 1;
}
