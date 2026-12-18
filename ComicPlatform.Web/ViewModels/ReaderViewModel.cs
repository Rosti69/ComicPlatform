using ComicPlatform.Data.Entities;

namespace ComicPlatform.Web.ViewModels;

public class ReaderViewModel
{
    public Chapter Chapter { get; init; } = null!;
    public int? SavedPageNumber { get; init; }
    public int? SelectedPageNumber { get; init; }
}
