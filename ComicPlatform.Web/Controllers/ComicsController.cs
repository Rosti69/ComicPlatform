
using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Controllers;

public class ComicsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public ComicsController(
        ApplicationDbContext context,
        UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Comics
    public async Task<IActionResult> Index()
    {
        var comics = await _context.Comics
            .Include(c => c.Author)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(comics);
    }

    // GET: /Comics/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var comic = await _context.Comics
            .Include(c => c.Author)
            .Include(c => c.Chapters)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comic == null)
            return NotFound();

        return View(comic);
    }

    // GET: /Comics/Create
    [Authorize]
    public IActionResult Create()
    {
        return View(new ComicViewModel());
    }

    // POST: /Comics/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Create(ComicViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var comic = new Comic
        {
            Title = model.Title,
            Description = model.Description,
            CoverImageUrl = model.CoverImageUrl,
            Status = model.Status,
            AuthorId = user.Id,
            CreatedAt = DateTime.UtcNow
        };

        if (comic.Status == ComicStatus.Published)
            comic.PublishedAt = DateTime.UtcNow;

        _context.Comics.Add(comic);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Комиксът беше добавен успешно!";

        return RedirectToAction(nameof(Index));
    }

    // GET: /Comics/Edit/5
    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var comic = await _context.Comics.FindAsync(id);

        if (comic == null)
            return NotFound();

        if (!await CanManageComic(comic))
            return Forbid();

        var model = new ComicViewModel
        {
            Id = comic.Id,
            Title = comic.Title,
            Description = comic.Description,
            CoverImageUrl = comic.CoverImageUrl,
            Status = comic.Status
        };

        return View(model);
    }

    // POST: /Comics/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Edit(
        int id,
        ComicViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        var comic = await _context.Comics.FindAsync(id);

        if (comic == null)
            return NotFound();

        if (!await CanManageComic(comic))
            return Forbid();

        comic.Title = model.Title;
        comic.Description = model.Description;
        comic.CoverImageUrl = model.CoverImageUrl;
        comic.Status = model.Status;
        comic.UpdatedAt = DateTime.UtcNow;

        if (comic.Status == ComicStatus.Published &&
            comic.PublishedAt == null)
        {
            comic.PublishedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Комиксът беше редактиран успешно!";

        return RedirectToAction(nameof(Index));
    }

    // GET: /Comics/Delete/5
    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var comic = await _context.Comics
            .Include(c => c.Author)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comic == null)
            return NotFound();

        if (!await CanManageComic(comic))
            return Forbid();

        return View(comic);
    }

    // POST: /Comics/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var comic = await _context.Comics.FindAsync(id);

        if (comic == null)
            return NotFound();

        if (!await CanManageComic(comic))
            return Forbid();

        // Do not delete a comic that already has related records.
        var hasRelatedData =
            await _context.Chapters.AnyAsync(c => c.ComicId == id) ||
            await _context.Comments.AnyAsync(c => c.ComicId == id) ||
            await _context.Ratings.AnyAsync(r => r.ComicId == id) ||
            await _context.Favorites.AnyAsync(f => f.ComicId == id) ||
            await _context.ReadingProgresses.AnyAsync(p => p.ComicId == id);

        if (hasRelatedData)
        {
            TempData["ErrorMessage"] =
                "Комиксът не може да бъде изтрит, защото има свързани записи.";

            return RedirectToAction(nameof(Index));
        }

        _context.Comics.Remove(comic);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Комиксът беше изтрит успешно!";

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanManageComic(Comic comic)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return false;

        if (await _userManager.IsInRoleAsync(user, "Administrator"))
            return true;

        return comic.AuthorId == user.Id;
    }
}
