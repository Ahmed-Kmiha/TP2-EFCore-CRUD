using System.ComponentModel.DataAnnotations;

namespace CinemaApp.ViewModels;

public record RentalRow(string MovieName, string CustomerName, DateTime RentedAt);

public class RentalCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez choisir un film.")]
    public int MovieId { get; set; }

    [Required(ErrorMessage = "Le nom du client est obligatoire.")]
    [StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;
}
