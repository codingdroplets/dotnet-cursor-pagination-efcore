namespace CursorPagination.Api.Models;

/// <summary>
/// Represents a product entity stored in the database.
/// </summary>
public class Product
{
    /// <summary>
    /// Unique identifier — used as the cursor for keyset/cursor pagination.
    /// Indexed in production SQL Server to guarantee O(1) seek performance.
    /// </summary>
    public int Id { get; set; }

    /// <summary>Name of the product.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Product category.</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Unit price of the product.</summary>
    public decimal Price { get; set; }

    /// <summary>UTC timestamp when the product was created.</summary>
    public DateTime CreatedAt { get; set; }
}
