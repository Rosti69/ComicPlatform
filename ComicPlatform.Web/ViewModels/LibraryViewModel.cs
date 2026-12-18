using ComicPlatform.Data.Entities;

namespace ComicPlatform.Web.ViewModels;

public class LibraryViewModel
{
    public IReadOnlyList<Favorite> Favorites { get; init; } = [];
    public IReadOnlyList<ReadingProgress> ReadingProgress { get; init; } = [];
    public IReadOnlyList<Notification> Notifications { get; init; } = [];
}
