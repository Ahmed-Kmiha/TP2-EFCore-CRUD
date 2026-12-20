using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class ReviewController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ReviewService _reviews;

    public ReviewController(ApplicationDbContext db, ReviewService reviews)
    {
        _db = db;
        _reviews = reviews;
    }

    // GET: /Review/Index/1 (id = identifiant du film)
    public async Task<IActionResult> Index(int id)
    {
        if (!await LoadMovieNameAsync(id)) return NotFound();
        return View(await _reviews.GetByMovieAsync(id));
    }

    public async Task<IActionResult> Create(int id)
    {
        if (!await LoadMovieNameAsync(id)) return NotFound();
        return View(new Review { MovieId = id, Rating = 5 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("MovieId,Rating,Comment")] Review review, string? tagList)
    {
        if (!await LoadMovieNameAsync(review.MovieId)) return NotFound();
        if (!ModelState.IsValid) return View(review);

        var tags = (tagList ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        review.Tags = tags.Length > 0 ? tags.ToList() : null;
        await _reviews.AddAsync(review);
        return RedirectToAction(nameof(Index), new { id = review.MovieId });
    }

    private async Task<bool> LoadMovieNameAsync(int movieId)
    {
        ViewBag.MovieId = movieId;
        ViewBag.MovieName = await _db.Movies.Where(m => m.Id == movieId).Select(m => m.Name).FirstOrDefaultAsync();
        return ViewBag.MovieName is not null;
    }
}
