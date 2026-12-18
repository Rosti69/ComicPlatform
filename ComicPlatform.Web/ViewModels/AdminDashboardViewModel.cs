using ComicPlatform.Data.Entities;

namespace ComicPlatform.Web.ViewModels;

public class AdminDashboardViewModel
{
    public int ComicCount { get; init; }
    public int UserCount { get; init; }
    public int CommentCount { get; init; }
    public int ReadingCount { get; init; }
    public IReadOnlyList<ContentReport> Reports { get; init; } = [];
    public IReadOnlyList<Comment> RecentComments { get; init; } = [];
    public IReadOnlyList<AppUser> Users { get; init; } = [];
    public IReadOnlyList<Genre> Genres { get; init; } = [];
    public IReadOnlyList<Tag> Tags { get; init; } = [];
}
