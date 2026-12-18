using ComicPlatform.Data.Entities;
using ComicPlatform.Core.Services;
using Xunit;

namespace ComicPlatform.Tests;

public class ComicWorkflowTests
{
    [Fact]
    public void NextChapterNumberStartsAtOneAndUsesTheMaximum()
    {
        Assert.Equal(1, ComicWorkflowRules.GetNextChapterNumber([]));
        Assert.Equal(6, ComicWorkflowRules.GetNextChapterNumber(
        [
            new Chapter { ChapterNumber = 1 },
            new Chapter { ChapterNumber = 5 },
            new Chapter { ChapterNumber = 2 }
        ]));
    }

    [Fact]
    public void PublishingRequiresAtLeastOnePage()
    {
        Assert.False(ComicWorkflowRules.CanPublish([]));
        Assert.False(ComicWorkflowRules.CanPublish([new Chapter()]));
        Assert.True(ComicWorkflowRules.CanPublish(
            [new Chapter { Pages = [new ComicPage { PageNumber = 1, ImageUrl = "https://example.test/1.jpg" }] }]));
    }

    [Theory]
    [InlineData("https://example.test/page.jpg", true)]
    [InlineData("http://example.test/page.jpg", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("file:///private/page.jpg", false)]
    [InlineData("/images/page.jpg", false)]
    [InlineData("", false)]
    public void PageImagesOnlyAcceptHttpUrls(string? url, bool expected) =>
        Assert.Equal(expected, ComicWorkflowRules.IsValidImageUrl(url));

    [Theory]
    [InlineData("  Adventure & Fantasy  ", "adventure-fantasy")]
    [InlineData("Драма", "драма")]
    [InlineData("   ", "")]
    public void SlugsAreNormalized(string value, string expected) =>
        Assert.Equal(expected, ComicWorkflowRules.CreateSlug(value));
}
