namespace CursorPagination.Api.Models;

/// <summary>
/// Generic paged result envelope for cursor-based (keyset) pagination.
/// </summary>
/// <typeparam name="T">The type of items in the page.</typeparam>
public class PagedResult<T>
{
    /// <summary>Items in the current page.</summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>
    /// Cursor token for the next page.
    /// NULL when there are no more results — the client should stop paginating.
    /// </summary>
    public int? NextCursor { get; init; }

    /// <summary>
    /// Cursor token for the previous page (set when AfterCursor was supplied).
    /// </summary>
    public int? PreviousCursor { get; init; }

    /// <summary>Whether a next page exists.</summary>
    public bool HasNextPage => NextCursor.HasValue;

    /// <summary>Whether a previous page exists.</summary>
    public bool HasPreviousPage => PreviousCursor.HasValue;

    /// <summary>Number of items returned in this page.</summary>
    public int Count => Items.Count;
}
