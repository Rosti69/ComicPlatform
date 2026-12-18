using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Services;

public class ComicWorkflowService
{
    private readonly ApplicationDbContext _context;

    public ComicWorkflowService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> PublishAsync(int comicId)
    {
        var comic = await _context.Comics
            .Include(c => c.Chapters)
                .ThenInclude(c => c.Pages)
            .FirstOrDefaultAsync(c => c.Id == comicId);
        if (comic == null)
            return false;
        if (!ComicWorkflowRules.CanPublish(comic.Chapters))
            return false;

        comic.Status = ComicStatus.Published;
        comic.PublishedAt ??= DateTime.UtcNow;
        comic.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }
}
