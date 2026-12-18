using ComicPlatform.Data.Entities;

namespace ComicPlatform.Core.Services;

public static class ComicWorkflowRules
{
    public static int GetNextChapterNumber(IEnumerable<Chapter> chapters) =>
        chapters.Select(chapter => chapter.ChapterNumber).DefaultIfEmpty().Max() + 1;

    public static bool CanPublish(IEnumerable<Chapter> chapters) =>
        chapters.Any(chapter => chapter.Pages.Any());

    public static bool IsValidImageUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    public static string CreateSlug(string value)
    {
        var slug = new System.Text.StringBuilder();
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
                slug.Append(character);
            else if (slug.Length > 0 && slug[^1] != '-')
                slug.Append('-');
        }

        return slug.ToString().Trim('-');
    }
}
