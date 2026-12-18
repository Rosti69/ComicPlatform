using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Controllers;

[Authorize]
public class LibraryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public LibraryController(ApplicationDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var model = new LibraryViewModel
        {
            Favorites = await _context.Favorites
                .Where(f => f.UserId == user.Id)
                .Include(f => f.Comic)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync(),
            ReadingProgress = await _context.ReadingProgresses
                .Where(p => p.UserId == user.Id)
                .Include(p => p.Comic)
                .Include(p => p.Chapter)
                .OrderByDescending(p => p.LastReadAt)
                .ToListAsync(),
            Notifications = await _context.Notifications
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedAt)
                .Take(20)
                .ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int comicId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var comic = await _context.Comics
            .FirstOrDefaultAsync(c => c.Id == comicId && c.Status != ComicStatus.Draft);
        if (comic == null)
            return NotFound();

        if (!await _context.Favorites.AnyAsync(f => f.ComicId == comicId && f.UserId == user.Id))
        {
            _context.Favorites.Add(new Favorite { ComicId = comicId, UserId = user.Id });
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int comicId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var favorite = await _context.Favorites
            .FirstOrDefaultAsync(f => f.ComicId == comicId && f.UserId == user.Id);
        if (favorite != null)
        {
            _context.Favorites.Remove(favorite);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProgress(int chapterId, int pageNumber)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var chapter = await _context.Chapters
            .Include(c => c.Pages)
            .FirstOrDefaultAsync(c => c.Id == chapterId && c.IsPublished);
        if (chapter == null || !chapter.Pages.Any(p => p.PageNumber == pageNumber))
            return BadRequest("Invalid chapter or page.");

        var progress = await _context.ReadingProgresses
            .FirstOrDefaultAsync(p => p.UserId == user.Id && p.ComicId == chapter.ComicId);

        if (progress == null)
        {
            progress = new ReadingProgress { UserId = user.Id, ComicId = chapter.ComicId };
            _context.ReadingProgresses.Add(progress);
        }

        progress.ChapterId = chapterId;
        progress.PageNumber = pageNumber;
        progress.LastReadAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Прогресът е запазен.";
        return RedirectToAction("Read", "Comics", new { id = chapterId, page = pageNumber });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
        if (notification == null)
            return NotFound();

        notification.IsRead = true;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
