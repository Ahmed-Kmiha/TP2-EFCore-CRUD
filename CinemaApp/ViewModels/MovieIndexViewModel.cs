using CinemaApp.Models;

namespace CinemaApp.ViewModels;

public class MovieIndexViewModel
{
    public List<Movie> Movies { get; set; } = new();
    public string SortOrder { get; set; } = "name";
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }

    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // Un second clic sur la même colonne inverse le tri.
    public string NextNameSort => SortOrder == "name" ? "name_desc" : "name";
    public string NextGenreSort => SortOrder == "genre" ? "genre_desc" : "genre";
}
