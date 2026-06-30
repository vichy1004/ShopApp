using MongoDB.Driver;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoDatabase db)
    {
        _reviews = db.GetCollection<Review>("reviews");
    }

    public async Task<IEnumerable<Review>> GetAllAsync()
    {
        return await _reviews.Find(_ => true).ToListAsync();
    }

    public async Task<IEnumerable<Review>> GetByProductIdAsync(int productId)
    {
        return await _reviews.Find(r => r.ProductId == productId).ToListAsync();
    }

    public async Task AddAsync(Review review)
    {
        await _reviews.InsertOneAsync(review);
    }
}
