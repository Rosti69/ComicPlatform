using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using ComicPlatform.Core.Dtos;
using ComicPlatform.Core.Services;
using ComicPlatform.Web.Services;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Controllers;

public class ComicsController : Controller
{
    private const int PageSize = 12;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly ComicWorkflowService _workflow;

    public ComicsController(
        ApplicationDbContext context,
        UserManager<AppUser> userManager,
        ComicWorkflowService workflow)
    {
        _context = context;
        _userManager = userManager;
        _workflow = workflow;
    }

    public async Task<IActionResult> Index(
        int page = 1,
        int? genreId = null,
        int? tagId = null,
        string? search = null)
    {
        page = Math.Max(1, page);
        var comics = _context.Comics.AsNoTracking().AsQueryable();

        if (!User.IsInRole("Administrator"))
        {
            var userId = _userManager.GetUserId(User);
            comics = comics.Where(c => c.Status != ComicStatus.Draft ||
                (userId != null && c.AuthorId == userId));
        }

        if (genreId.HasValue)
            comics = comics.Where(c => c.ComicGenres.Any(g => g.GenreId == genreId.Value));
        if (tagId.HasValue)
            comics = comics.Where(c => c.ComicTags.Any(t => t.TagId == tagId.Value));
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            comics = comics.Where(c => c.Title.Contains(search) || c.Description.Contains(search));
        }

        var totalCount = await comics.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);

        var model = new ComicCatalogViewModel
        {
            Comics = await comics
                .Include(c => c.Author)
                .Include(c => c.ComicGenres).ThenInclude(g => g.Genre)
                .Include(c => c.ComicTags).ThenInclude(t => t.Tag)
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync(),
            Genres = await _context.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync(),
            Tags = await _context.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync(),
            GenreId = genreId,
            TagId = tagId,
            Search = search,
            Page = page,
            TotalPages = totalPages
        };

        return View(model);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var comic = await _context.Comics
            .Include(c => c.Author)
            .Include(c => c.Chapters)
            .Include(c => c.ComicGenres).ThenInclude(g => g.Genre)
            .Include(c => c.ComicTags).ThenInclude(t => t.Tag)
            .Include(c => c.Ratings).ThenInclude(r => r.User)
            .Include(c => c.Comments).ThenInclude(c => c.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comic == null)
            return NotFound();

        var userId = _userManager.GetUserId(User);
        if (comic.Status == ComicStatus.Draft &&
            !User.IsInRole("Administrator") &&
            comic.AuthorId != userId)
        {
            return NotFound();
        }

        var isInLibrary = userId != null &&
            await _context.Favorites.AnyAsync(f => f.UserId == userId && f.ComicId == comic.Id);

        return View(new ComicDetailsViewModel { Comic = comic, IsInLibrary = isInLibrary });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AddReview(int id, ReviewViewModel review)
    {
        if (!await _context.Comics.AnyAsync(c => c.Id == id && c.Status != ComicStatus.Draft))
            return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Добави оценка и кратък отзив.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var rating = await _context.Ratings
            .FirstOrDefaultAsync(r => r.ComicId == id && r.UserId == user.Id);
        if (rating == null)
        {
            _context.Ratings.Add(new Rating
            {
                ComicId = id,
                UserId = user.Id,
                Value = review.Rating
            });
        }
        else
        {
            rating.Value = review.Rating;
            rating.CreatedAt = DateTime.UtcNow;
        }

        _context.Comments.Add(new Comment
        {
            ComicId = id,
            UserId = user.Id,
            Content = review.Comment.Trim()
        });

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Отзивът ти беше публикуван.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Read(int? id, int? page = null)
    {
        if (id == null)
            return NotFound();

        var chapter = await _context.Chapters
            .Include(c => c.Comic)
            .Include(c => c.Pages)
            .FirstOrDefaultAsync(c => c.Id == id && c.IsPublished);
        if (chapter == null)
            return NotFound();

        int? savedPage = null;
        var userId = _userManager.GetUserId(User);
        if (userId != null)
        {
            savedPage = await _context.ReadingProgresses
                .Where(p => p.UserId == userId && p.ComicId == chapter.ComicId)
                .Select(p => p.PageNumber)
                .FirstOrDefaultAsync();
        }

        return View(new ReaderViewModel
        {
            Chapter = chapter,
            SavedPageNumber = savedPage > 0 ? savedPage : null,
            SelectedPageNumber = page
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> AddChapter(int comicId, string title)
    {
        title = title?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > 150)
        {
            TempData["ErrorMessage"] = "Въведи заглавие до 150 символа.";
            return RedirectToAction(nameof(Details), new { id = comicId });
        }

        var comic = await _context.Comics.Include(c => c.Chapters)
            .FirstOrDefaultAsync(c => c.Id == comicId);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();

        _context.Chapters.Add(new Chapter
        {
            ComicId = comicId,
            ChapterNumber = ComicWorkflowRules.GetNextChapterNumber(comic.Chapters),
            Title = title
        });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = comicId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> AddPage(int chapterId, string imageUrl)
    {
        imageUrl = imageUrl?.Trim() ?? string.Empty;
        var chapter = await _context.Chapters.Include(c => c.Pages)
            .FirstOrDefaultAsync(c => c.Id == chapterId);
        if (chapter == null)
            return NotFound();

        var comic = await _context.Comics.FindAsync(chapter.ComicId);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();
        if (imageUrl.Length > 1000 || !ComicWorkflowRules.IsValidImageUrl(imageUrl))
        {
            TempData["ErrorMessage"] = "Въведи валиден http/https адрес на изображението.";
            return RedirectToAction(nameof(Details), new { id = chapter.ComicId });
        }

        _context.ComicPages.Add(new ComicPage
        {
            ChapterId = chapterId,
            PageNumber = chapter.Pages.Select(p => p.PageNumber).DefaultIfEmpty().Max() + 1,
            ImageUrl = imageUrl
        });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = chapter.ComicId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> PublishChapter(int chapterId)
    {
        var chapter = await _context.Chapters.Include(c => c.Pages)
            .FirstOrDefaultAsync(c => c.Id == chapterId);
        if (chapter == null)
            return NotFound();

        var comic = await _context.Comics.FindAsync(chapter.ComicId);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();
        if (chapter.Pages.Count == 0)
        {
            TempData["ErrorMessage"] = "Добави поне една страница преди публикуване.";
            return RedirectToAction(nameof(Details), new { id = comic.Id });
        }

        chapter.IsPublished = true;
        chapter.PublishedAt = DateTime.UtcNow;
        var followers = await _context.Favorites
            .Where(f => f.ComicId == comic.Id && f.UserId != comic.AuthorId)
            .Select(f => f.UserId)
            .Distinct()
            .ToListAsync();
        _context.Notifications.AddRange(followers.Select(userId => new Notification
        {
            UserId = userId,
            Type = "NewChapter",
            Message = $"Нова глава „{chapter.Title}“ на комикса „{comic.Title}“ е публикувана.",
            RelatedUrl = $"/Comics/Read/{chapter.Id}"
        }));

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = comic.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> Publish(int id)
    {
        var comic = await _context.Comics.FindAsync(id);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();
        var publishResult = await _workflow.PublishAsync(id);
        if (!publishResult.Succeeded)
        {
            TempData["ErrorMessage"] = publishResult.FailureReason switch
            {
                ComicPublishFailureReason.ComicNotFound => "Комиксът не беше намерен.",
                ComicPublishFailureReason.NoPages =>
                    "Публикуването изисква глава с поне една страница.",
                _ => throw new InvalidOperationException("Unknown comic publication failure.")
            };
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Комиксът е публикуван.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> Unpublish(int id)
    {
        var comic = await _context.Comics.FindAsync(id);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();

        comic.Status = ComicStatus.Draft;
        comic.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> Create()
    {
        var model = new ComicViewModel();
        await LoadCategoryOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> Create(ComicViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategoryOptionsAsync(model);
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var comic = new Comic
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CoverImageUrl = model.CoverImageUrl?.Trim(),
            Status = ComicStatus.Draft,
            AuthorId = user.Id
        };
        _context.Comics.Add(comic);
        await _context.SaveChangesAsync();
        await SaveCategoriesAsync(comic.Id, model.GenreIds, model.TagIds);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = comic.Id });
    }

    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var comic = await _context.Comics
            .Include(c => c.ComicGenres)
            .Include(c => c.ComicTags)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();

        var model = new ComicViewModel
        {
            Id = comic.Id,
            Title = comic.Title,
            Description = comic.Description,
            CoverImageUrl = comic.CoverImageUrl,
            GenreIds = comic.ComicGenres.Select(g => g.GenreId).ToList(),
            TagIds = comic.ComicTags.Select(t => t.TagId).ToList()
        };
        await LoadCategoryOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Author,Administrator")]
    public async Task<IActionResult> Edit(int id, ComicViewModel model)
    {
        if (id != model.Id)
            return NotFound();
        if (!ModelState.IsValid)
        {
            await LoadCategoryOptionsAsync(model);
            return View(model);
        }

        var comic = await _context.Comics
            .Include(c => c.ComicGenres)
            .Include(c => c.ComicTags)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (comic == null)
            return NotFound();
        if (!await CanManageAsync(comic))
            return Forbid();

        comic.Title = model.Title.Trim();
        comic.Description = model.Description.Trim();
        comic.CoverImageUrl = model.CoverImageUrl?.Trim();
        comic.UpdatedAt = DateTime.UtcNow;
        await SaveCategoriesAsync(comic.Id, model.GenreIds, model.TagIds);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var comic = await _context.Comics.Include(c => c.Author)
            .FirstOrDefaultAsync(c => c.Id == id);
        return comic == null ? NotFound() : View(comic);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var comic = await _context.Comics.FindAsync(id);
        if (comic == null)
            return NotFound();

        var hasRelatedData =
            await _context.Chapters.AnyAsync(c => c.ComicId == id) ||
            await _context.Comments.AnyAsync(c => c.ComicId == id) ||
            await _context.Ratings.AnyAsync(r => r.ComicId == id) ||
            await _context.Favorites.AnyAsync(f => f.ComicId == id) ||
            await _context.ReadingProgresses.AnyAsync(p => p.ComicId == id);
        if (hasRelatedData)
        {
            TempData["ErrorMessage"] = "Комиксът има свързани записи и не може да бъде изтрит.";
            return RedirectToAction(nameof(Index));
        }

        _context.Comics.Remove(comic);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanManageAsync(Comic comic)
    {
        if (User.IsInRole("Administrator"))
            return true;

        var user = await _userManager.GetUserAsync(User);
        return user != null &&
            comic.AuthorId == user.Id &&
            await _userManager.IsInRoleAsync(user, "Author");
    }

    private async Task LoadCategoryOptionsAsync(ComicViewModel model)
    {
        var genres = await _context.Genres.OrderBy(g => g.Name).ToListAsync();
        var tags = await _context.Tags.OrderBy(t => t.Name).ToListAsync();
        model.AvailableGenres = genres
            .Select(g => new SelectListItem(g.Name, g.Id.ToString(), model.GenreIds.Contains(g.Id)))
            .ToList();
        model.AvailableTags = tags
            .Select(t => new SelectListItem(t.Name, t.Id.ToString(), model.TagIds.Contains(t.Id)))
            .ToList();
    }

    private async Task SaveCategoriesAsync(int comicId, IEnumerable<int> genreIds, IEnumerable<int> tagIds)
    {
        var oldGenres = await _context.ComicGenres.Where(g => g.ComicId == comicId).ToListAsync();
        var oldTags = await _context.ComicTags.Where(t => t.ComicId == comicId).ToListAsync();
        _context.ComicGenres.RemoveRange(oldGenres);
        _context.ComicTags.RemoveRange(oldTags);

        var selectedGenres = genreIds.Distinct().ToHashSet();
        var selectedTags = tagIds.Distinct().ToHashSet();
        var validGenres = await _context.Genres.Where(g => selectedGenres.Contains(g.Id))
            .Select(g => g.Id).ToListAsync();
        var validTags = await _context.Tags.Where(t => selectedTags.Contains(t.Id))
            .Select(t => t.Id).ToListAsync();
        _context.ComicGenres.AddRange(validGenres.Select(id => new ComicGenre { ComicId = comicId, GenreId = id }));
        _context.ComicTags.AddRange(validTags.Select(id => new ComicTag { ComicId = comicId, TagId = id }));
    }
}
