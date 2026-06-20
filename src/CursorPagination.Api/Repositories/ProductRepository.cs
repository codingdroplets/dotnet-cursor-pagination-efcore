using CursorPagination.Api.Data;
using CursorPagination.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CursorPagination.Api.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IProductRepository"/>.
/// Demonstrates both cursor-based and offset-based pagination strategies.
/// </summary>
public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Cursor pagination algorithm:
    ///  1. Start from Id > afterCursor (or from the beginning if null).
    ///  2. Fetch pageSize + 1 rows; the extra row tells us whether a next page exists.
    ///  3. If we got pageSize + 1 rows, slice to pageSize and set NextCursor to the last item's Id.
    ///  4. The WHERE Id > cursor + ORDER BY Id ASC guarantees the database uses the primary-key
    ///     index for an O(1) seek regardless of how deep into the dataset we are.
    /// </remarks>
    public async Task<PagedResult<Product>> GetPagedAsync(
        int? afterCursor,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Guard: clamp page size between 1 and 100
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Build the base query with cursor filter
        var query = _db.Products.AsNoTracking().OrderBy(p => p.Id);

        if (afterCursor.HasValue)
        {
            // Exclusive seek: only fetch rows AFTER the cursor position
            query = (IOrderedQueryable<Product>)query.Where(p => p.Id > afterCursor.Value);
        }

        // Fetch one extra to detect whether another page exists
        var items = await query
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken);

        var hasNextPage = items.Count > pageSize;
        if (hasNextPage)
        {
            // Remove the sentinel item — it is not part of this page
            items.RemoveAt(items.Count - 1);
        }

        return new PagedResult<Product>
        {
            Items = items,
            // NextCursor is the Id of the last item on this page
            NextCursor = hasNextPage ? items[^1].Id : null,
            // PreviousCursor: when a cursor was provided, the caller can page back
            PreviousCursor = afterCursor.HasValue ? items.FirstOrDefault()?.Id : null
        };
    }

    /// <inheritdoc />
    /// <remarks>
    /// Offset pagination uses Skip(offset) + Take(pageSize).
    /// This is O(N) — the database must scan and discard `offset` rows before returning results.
    /// Fine for small tables; avoid for tables with millions of rows.
    /// </remarks>
    public async Task<OffsetPagedResult<Product>> GetOffsetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var totalCount = await _db.Products.AsNoTracking().CountAsync(cancellationToken);

        var items = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new OffsetPagedResult<Product>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
