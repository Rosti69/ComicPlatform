using ComicPlatform.Data.Entities;

namespace ComicPlatform.Web.ViewModels;

public class ComicCatalogViewModel
{
    public IReadOnlyList<Comic> Comics { get; init; } = [];
    public IReadOnlyList<Genre> Genres { get; init; } = [];
    public IReadOnlyList<Tag> Tags { get; init; } = [];
    public int? GenreId { get; init; }
    public int? TagId { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
}
