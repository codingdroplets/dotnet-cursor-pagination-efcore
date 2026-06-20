using CursorPagination.Api.Models;

namespace CursorPagination.Api.Repositories;

/// <summary>
/// Contract for product data access with cursor (keyset) pagination support.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Returns a paged list of products using cursor-based (keyset) pagination.
    /// </summary>
    /// <param name="afterCursor">
    ///   Exclusive lower-bound cursor (the last Id seen on the previous page).
    ///   Pass null to start from the first page.
    /// </param>
    /// <param name="pageSize">Number of items per page (1–100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<PagedResult<Product>> GetPagedAsync(
        int? afterCursor,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a paged list of products using traditional offset/skip pagination.
    /// Provided for comparison purposes — prefer <see cref="GetPagedAsync"/> for large tables.
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Number of items per page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<OffsetPagedResult<Product>> GetOffsetPagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
