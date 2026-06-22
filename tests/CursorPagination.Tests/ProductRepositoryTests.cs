using CursorPagination.Api.Data;
using CursorPagination.Api.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CursorPagination.Tests;

/// <summary>
/// Unit tests for <see cref="ProductRepository"/> using EF Core InMemory provider.
/// Covers cursor pagination logic, offset pagination logic, and edge cases.
/// </summary>
public class ProductRepositoryTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly ProductRepository _repository;

    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated(); // Applies seeded data
        _repository = new ProductRepository(_db);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Cursor Pagination Tests
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetPagedAsync_FirstPage_ReturnsCorrectItemCount()
    {
        // Act
        var result = await _repository.GetPagedAsync(afterCursor: null, pageSize: 10);

        // Assert
        result.Items.Should().HaveCount(10);
        result.HasNextPage.Should().BeTrue("50 seeded products exist");
        result.HasPreviousPage.Should().BeFalse("this is the first page");
    }

    [Fact]
    public async Task GetPagedAsync_FirstPage_ItemsAreSortedById()
    {
        // Act
        var result = await _repository.GetPagedAsync(afterCursor: null, pageSize: 10);

        // Assert — cursor pagination must return items in stable ascending order
        result.Items.Should().BeInAscendingOrder(p => p.Id);
    }

    [Fact]
    public async Task GetPagedAsync_FirstPageCursor_MatchesLastItemId()
    {
        // Act
        var result = await _repository.GetPagedAsync(afterCursor: null, pageSize: 10);

        // The NextCursor should equal the Id of the last item on this page
        result.NextCursor.Should().Be(result.Items[^1].Id);
    }

    [Fact]
    public async Task GetPagedAsync_SecondPage_StartsBeyondFirstPageCursor()
    {
        // Arrange — get first page cursor
        var page1 = await _repository.GetPagedAsync(afterCursor: null, pageSize: 10);
        var cursor = page1.NextCursor!.Value;

        // Act — fetch second page
        var page2 = await _repository.GetPagedAsync(afterCursor: cursor, pageSize: 10);

        // Assert — first item on page 2 should be immediately after the cursor
        page2.Items.Min(p => p.Id).Should().BeGreaterThan(cursor);
        page2.Items.Should().HaveCount(10);
    }

    [Fact]
    public async Task GetPagedAsync_LastPage_HasNoNextCursor()
    {
        // Act — fetch last page (50 products, page size 10 → last page starts at cursor=40)
        var result = await _repository.GetPagedAsync(afterCursor: 45, pageSize: 10);

        // Assert
        result.HasNextPage.Should().BeFalse();
        result.NextCursor.Should().BeNull();
        result.Items.Should().HaveCount(5, "only 5 products remain after Id=45");
    }

    [Fact]
    public async Task GetPagedAsync_ExactPageBoundary_ReturnsFullPageAndHasNextPage()
    {
        // 50 products; a page that exactly fills pageSize while more rows remain must
        // return a full page AND signal a next page. This exercises the +1 sentinel:
        // the repository fetches pageSize + 1 rows to detect the additional page.
        var result = await _repository.GetPagedAsync(afterCursor: null, pageSize: 25);

        result.Items.Should().HaveCount(25);
        result.HasNextPage.Should().BeTrue("25 products remain after a full first page");
        result.NextCursor.Should().Be(25);
    }

    [Fact]
    public async Task GetPagedAsync_PageSizeClamped_WhenExceeds100()
    {
        // pageSize>100 should be clamped inside the repository
        var result = await _repository.GetPagedAsync(afterCursor: null, pageSize: 999);

        result.Items.Count.Should().BeLessThanOrEqualTo(100);
    }

    [Fact]
    public async Task GetPagedAsync_NoCursorAfterLastPage_ReturnsEmptyResult()
    {
        // Cursor pointing beyond the last product → no items
        var result = await _repository.GetPagedAsync(afterCursor: 9999, pageSize: 10);

        result.Items.Should().BeEmpty();
        result.HasNextPage.Should().BeFalse();
    }

    // ────────────────────────────────────────────────────────────────────────
    // Offset Pagination Tests
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetOffsetPagedAsync_Page1_ReturnsTotalCountAndItems()
    {
        // Act
        var result = await _repository.GetOffsetPagedAsync(page: 1, pageSize: 10);

        // Assert
        result.TotalCount.Should().Be(50);
        result.Items.Should().HaveCount(10);
        result.HasPreviousPage.Should().BeFalse();
        result.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public async Task GetOffsetPagedAsync_LastPage_HasCorrectCount()
    {
        // 50 products, page 5 of 5 (pageSize=10)
        var result = await _repository.GetOffsetPagedAsync(page: 5, pageSize: 10);

        result.Items.Should().HaveCount(10);
        result.HasNextPage.Should().BeFalse();
        result.TotalPages.Should().Be(5);
    }

    [Fact]
    public async Task GetOffsetPagedAsync_BeyondLastPage_ReturnsEmpty()
    {
        var result = await _repository.GetOffsetPagedAsync(page: 99, pageSize: 10);

        result.Items.Should().BeEmpty();
        result.Page.Should().Be(99);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Full traversal: walk all 50 products via cursor pagination
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetPagedAsync_FullTraversal_YieldsAll50Products()
    {
        var allIds = new List<int>();
        int? cursor = null;
        const int pageSize = 15;

        while (true)
        {
            var page = await _repository.GetPagedAsync(afterCursor: cursor, pageSize: pageSize);
            allIds.AddRange(page.Items.Select(p => p.Id));

            if (!page.HasNextPage) break;
            cursor = page.NextCursor;
        }

        allIds.Should().HaveCount(50, "all 50 seeded products should be returned");
        allIds.Should().BeInAscendingOrder("cursor pagination must maintain sort stability");
        allIds.Should().OnlyHaveUniqueItems("no duplicates should appear across pages");
    }

    public void Dispose()
    {
        _db.Dispose();
    }
}
