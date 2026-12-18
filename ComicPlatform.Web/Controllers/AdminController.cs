using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using ComicPlatform.Core.Services;
using ComicPlatform.Web.Services;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            ComicCount = await _context.Comics.CountAsync(),
            UserCount = await _userManager.Users.CountAsync(),
            CommentCount = await _context.Comments.CountAsync(c => !c.IsDeleted),
            ReadingCount = await _context.ReadingProgresses.CountAsync(),
            Reports = await _context.ContentReports
                .Where(r => !r.IsResolved)
                .Include(r => r.Reporter)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync(),
            RecentComments = await _context.Comments
                .Include(c => c.User)
                .Include(c => c.Comic)
                .OrderByDescending(c => c.CreatedAt)
                .Take(20)
                .ToListAsync(),
            Users = await _userManager.Users.OrderBy(u => u.DisplayName).Take(50).ToListAsync(),
            Genres = await _context.Genres.OrderBy(g => g.Name).ToListAsync(),
            Tags = await _context.Tags.OrderBy(t => t.Name).ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModerateComment(int commentId, bool hide)
    {
        var comment = await _context.Comments.FindAsync(commentId);
        if (comment == null)
            return NotFound();

        comment.IsDeleted = hide;
        comment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveReport(int reportId, bool hideContent)
    {
        var report = await _context.ContentReports.FindAsync(reportId);
        if (report == null)
            return NotFound();

        if (hideContent && report.TargetType == "Comment")
        {
            var comment = await _context.Comments.FindAsync(report.TargetId);
            if (comment != null)
                comment.IsDeleted = true;
        }
        else if (hideContent && report.TargetType == "Comic")
        {
            var comic = await _context.Comics.FindAsync(report.TargetId);
            if (comic != null)
                comic.Status = ComicStatus.Draft;
        }

        report.IsResolved = true;
        report.ResolvedAt = DateTime.UtcNow;
        report.ModeratorId = _userManager.GetUserId(User);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserLockout(string userId)
    {
        var target = await _userManager.FindByIdAsync(userId);
        var currentUserId = _userManager.GetUserId(User);
        if (target == null)
            return NotFound();
        if (target.Id == currentUserId || await _userManager.IsInRoleAsync(target, "Administrator"))
            return BadRequest("Administrator accounts cannot be locked out here.");

        target.LockoutEnabled = true;
        var lockoutEnd = await _userManager.GetLockoutEndDateAsync(target);
        var result = lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow
            ? await _userManager.SetLockoutEndDateAsync(target, null)
            : await _userManager.SetLockoutEndDateAsync(target, DateTimeOffset.MaxValue);
        if (!result.Succeeded)
            return Problem(string.Join("; ", result.Errors.Select(error => error.Description)));

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddGenre(string name)
    {
        var result = await AddCategoryAsync(name, isGenre: true);
        if (!result)
            TempData["ErrorMessage"] = "Въведи уникално име за жанра.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTag(string name)
    {
        var result = await AddCategoryAsync(name, isGenre: false);
        if (!result)
            TempData["ErrorMessage"] = "Въведи уникално име за тага.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> AddCategoryAsync(string name, bool isGenre)
    {
        name = name?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > 80)
            return false;

        var slug = ComicWorkflowRules.CreateSlug(name);
        if (slug.Length == 0)
            return false;
        if (isGenre)
        {
            if (await _context.Genres.AnyAsync(x => x.Name == name || x.Slug == slug))
                return false;
            _context.Genres.Add(new Genre { Name = name, Slug = slug });
        }
        else
        {
            if (await _context.Tags.AnyAsync(x => x.Name == name || x.Slug == slug))
                return false;
            _context.Tags.Add(new Tag { Name = name, Slug = slug });
        }

        await _context.SaveChangesAsync();
        return true;
    }

}
