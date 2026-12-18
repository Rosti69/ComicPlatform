namespace ComicPlatform.Core.Dtos;

public enum ComicPublishFailureReason
{
    ComicNotFound,
    NoPages
}

public sealed record ComicPublishResultDto(
    bool Succeeded,
    ComicPublishFailureReason? FailureReason = null);
