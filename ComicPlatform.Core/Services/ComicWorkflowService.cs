using ComicPlatform.Core.Dtos;
using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Core.Services;

public class ComicWorkflowService
{
    private readonly ApplicationDbContext _context;

    public ComicWorkflowService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ComicPublishResultDto> PublishAsync(int comicId)
    {
        var comic = await _context.Comics
            .Include(c => c.Chapters)
                .ThenInclude(c => c.Pages)
            .FirstOrDefaultAsync(c => c.Id == comicId);
        if (comic == null)
            return new(false, ComicPublishFailureReason.ComicNotFound);
        if (!ComicWorkflowRules.CanPublish(comic.Chapters))
            return new(false, ComicPublishFailureReason.NoPages);

        comic.Status = ComicStatus.Published;
        comic.PublishedAt ??= DateTime.UtcNow;
        comic.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return new(true);
    }
}
