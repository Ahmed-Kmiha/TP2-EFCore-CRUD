using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class MovieController : Controller
{
    private const int MaxPageSize = 50;
    private readonly ApplicationDbContext _db;

    public MovieController(ApplicationDbContext db) => _db = db;

    // GET: /Movie?sortOrder=genre&page=2&pageSize=5
    public async Task<IActionResult> Index(string sortOrder = "name", int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Movies.AsNoTracking().Include(m => m.Genre);

        // Le tri se termine par Id : sans ordre total, une ligne peut apparaître sur deux pages.
        var sorted = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
            _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };

        var totalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return View(new MovieIndexViewModel
        {
            Movies = await sorted.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var movie = await FindWithGenreAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        await CheckGenreAsync(movie);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie input)
    {
        if (id != input.Id) return BadRequest();

        await CheckGenreAsync(input);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }

        // L'entité est suivie : l'UPDATE ne porte que sur les colonnes réellement modifiées.
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();

        movie.Name = input.Name;
        movie.GenreId = input.GenreId;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await FindWithGenreAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<Movie?> FindWithGenreAsync(int id)
        => _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    private async Task CheckGenreAsync(Movie movie)
    {
        if (!await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre existant.");
    }

    private async Task LoadGenresAsync(int? selected = null)
        => ViewBag.Genres = new SelectList(
            await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync(), "Id", "Name", selected);
}
