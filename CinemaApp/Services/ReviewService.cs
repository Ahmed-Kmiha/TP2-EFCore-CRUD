using CinemaApp.Models;
using MongoDB.Driver;

namespace CinemaApp.Services;

public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IMongoDatabase database) => _reviews = database.GetCollection<Review>("reviews");

    public Task<List<Review>> GetByMovieAsync(int movieId)
        => _reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);
}
