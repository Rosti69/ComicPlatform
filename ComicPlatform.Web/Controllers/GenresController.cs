using ComicPlatform.Data;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ComicPlatform.Web.Controllers;

public class GenresController : Controller
{
    private readonly ApplicationDbContext _context;

    public GenresController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var genres = await _context.Genres
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();
        return View(genres);
    }

    public async Task<IActionResult> Details(int id)
    {
        var genre = await _context.Genres
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id);
        if (genre == null)
            return NotFound();

        var comics = await _context.Comics
            .AsNoTracking()
            .Where(comic => comic.ComicGenres.Any(link => link.GenreId == id) &&
                comic.Status != ComicPlatform.Data.Entities.ComicStatus.Draft)
            .Include(c => c.Author)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(new GenreCatalogViewModel { Genre = genre, Comics = comics });
    }
}
