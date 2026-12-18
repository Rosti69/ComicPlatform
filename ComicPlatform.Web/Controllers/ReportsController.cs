using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public ReportsController(ApplicationDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReportViewModel model)
    {
        var targetExists = model.TargetType switch
        {
            "Comic" => await _context.Comics.AnyAsync(c => c.Id == model.TargetId),
            "Comment" => await _context.Comments.AnyAsync(c => c.Id == model.TargetId && !c.IsDeleted),
            _ => false
        };

        if (!targetExists)
            return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Напиши кратка причина за сигнала.";
            return RedirectToAction("Details", "Comics", new { id = model.TargetId });
        }

        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        _context.ContentReports.Add(new ContentReport
        {
            TargetType = model.TargetType,
            TargetId = model.TargetId,
            Reason = model.Reason.Trim(),
            ReporterId = userId
        });
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Сигналът е изпратен за преглед.";

        var comicId = model.TargetType == "Comment"
            ? await _context.Comments
                .Where(c => c.Id == model.TargetId)
                .Select(c => c.ComicId)
                .FirstAsync()
            : model.TargetId;
        return RedirectToAction("Details", "Comics", new { id = comicId });
    }
}
