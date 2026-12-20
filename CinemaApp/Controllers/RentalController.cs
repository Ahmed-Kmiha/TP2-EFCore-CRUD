using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

/// <summary>Utilise les deux contextes pour observer leur comportement dans une même application.</summary>
public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalController(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<IActionResult> Index()
    {
        // Même base : la jointure location - client est possible en SQL.
        var rentals = await _rental.Rentals.AsNoTracking()
            .Join(_rental.Customers, r => r.CustomerId, c => c.Id,
                  (r, c) => new { r.MovieId, CustomerName = c.Name, r.RentedAt })
            .OrderByDescending(x => x.RentedAt)
            .ToListAsync();

        // Autre base : il faut une seconde requête, puis un assemblage en mémoire.
        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var names = await _catalog.Movies
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return View(rentals
            .Select(r => new RentalRow(names.GetValueOrDefault(r.MovieId, "(film supprimé)"), r.CustomerName, r.RentedAt))
            .ToList());
    }

    public async Task<IActionResult> Create()
    {
        await LoadMoviesAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalCreateViewModel input)
    {
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == input.MovieId && m.IsAvailable);
        if (movie is null)
            ModelState.AddModelError(nameof(input.MovieId), "Ce film n'est pas disponible.");

        if (!ModelState.IsValid)
        {
            await LoadMoviesAsync();
            return View(input);
        }

        var customer = await _rental.Customers.FirstOrDefaultAsync(c => c.Name == input.CustomerName);
        if (customer is null)
        {
            customer = new Customer { Name = input.CustomerName };
            _rental.Customers.Add(customer);
            await _rental.SaveChangesAsync();
        }

        _rental.Rentals.Add(new Rental { MovieId = movie!.Id, CustomerId = customer.Id, RentedAt = DateTime.Now });
        movie.IsAvailable = false;

        // Deux bases, donc deux transactions : si la seconde échoue, la première reste validée.
        // Le problème est traité au TP3 (RentalService).
        await _rental.SaveChangesAsync();
        await _catalog.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMoviesAsync()
        => ViewBag.Movies = new SelectList(
            await _catalog.Movies.AsNoTracking().Where(m => m.IsAvailable).OrderBy(m => m.Name).ToListAsync(), "Id", "Name");
}
