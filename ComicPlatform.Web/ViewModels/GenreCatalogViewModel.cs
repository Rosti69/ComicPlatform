using ComicPlatform.Data.Entities;

namespace ComicPlatform.Web.ViewModels;

public class GenreCatalogViewModel
{
    public Genre Genre { get; init; } = null!;
    public IReadOnlyList<Comic> Comics { get; init; } = [];
}
