using CursorPagination.Api.Models;
using CursorPagination.Api.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CursorPagination.Api.Controllers;

/// <summary>
/// Demonstrates cursor-based (keyset) pagination vs offset pagination
/// using an ASP.NET Core Web API and EF Core.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _repository;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductRepository repository, ILogger<ProductsController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Get products using cursor-based (keyset) pagination — recommended for large datasets.
    /// </summary>
    /// <param name="afterCursor">
    ///   The exclusive lower-bound cursor (Id of the last item on the previous page).
    ///   Omit (or pass null) to fetch the first page.
    /// </param>
    /// <param name="pageSize">
    ///   Number of items to return (1–100). Defaults to 10.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of products with cursor tokens for navigation.</returns>
    /// <response code="200">Returns the requested page of products.</response>
    /// <response code="400">If pageSize is out of range.</response>
    [HttpGet("cursor")]
    [ProducesResponseType(typeof(PagedResult<Product>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<Product>>> GetCursorPaged(
        [FromQuery] int? afterCursor = null,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 100)
            return BadRequest($"pageSize must be between 1 and 100. Got: {pageSize}.");

        _logger.LogInformation(
            "Cursor pagination request — afterCursor={AfterCursor}, pageSize={PageSize}",
            afterCursor, pageSize);

        var result = await _repository.GetPagedAsync(afterCursor, pageSize, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Get products using offset (skip/take) pagination — provided for comparison.
    /// Use cursor pagination for tables with more than ~10,000 rows.
    /// </summary>
    /// <param name="page">Page number (1-based). Defaults to 1.</param>
    /// <param name="pageSize">Number of items per page (1–100). Defaults to 10.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of products with total count and page metadata.</returns>
    /// <response code="200">Returns the requested page of products.</response>
    /// <response code="400">If page or pageSize is invalid.</response>
    [HttpGet("offset")]
    [ProducesResponseType(typeof(OffsetPagedResult<Product>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OffsetPagedResult<Product>>> GetOffsetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
            return BadRequest("page must be >= 1.");

        if (pageSize is < 1 or > 100)
            return BadRequest($"pageSize must be between 1 and 100. Got: {pageSize}.");

        _logger.LogInformation(
            "Offset pagination request — page={Page}, pageSize={PageSize}",
            page, pageSize);

        var result = await _repository.GetOffsetPagedAsync(page, pageSize, cancellationToken);

        return Ok(result);
    }
}
