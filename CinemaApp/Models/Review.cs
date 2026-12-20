using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CinemaApp.Models;

/// <summary>Document MongoDB : avis d'un client sur un film.</summary>
public class Review
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int Rating { get; set; }

    // Champs facultatifs : absents du document s'ils ne sont pas renseignés.
    [BsonIgnoreIfNull]
    public string? Comment { get; set; }

    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Tout champ inconnu de la classe est conservé ici au lieu de provoquer une erreur de lecture.
    [BsonExtraElements]
    public BsonDocument? Extra { get; set; }
}
