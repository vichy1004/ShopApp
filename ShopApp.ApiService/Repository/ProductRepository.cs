using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

public class ProductRepository : IProductRepository
{
    private readonly ShopAppContext _dc;

    private readonly IMongoCollection<Review> _reviews;

    public ProductRepository(ShopAppContext dc, IMongoDatabase mongo)
    {
        _dc = dc;
        _reviews = mongo.GetCollection<Review>("reviews");
    }

    public async Task<IEnumerable<ProductModel>> GetAllAsync()
    {
        return await _dc.Products
            .Select(x => x.ToProductModel())
            .ToListAsync();
    }

    public async Task<ProductModel> AddAsync(ProductDTO dto)
    {
        var p = new Product { Name = dto.Name };

        _dc.Products.Add(p);
        await _dc.SaveChangesAsync();

        return p.ToProductModel();
    }

    public async Task<double?> GetAvgRatingAsync(int id)
    {
        var result = await _reviews
            .Aggregate()
            .Match(r => r.ProductId == id)
            .Group(r => r.ProductId, g => new {
                AvgRating = g.Average(r => r.Rating)
            })
            .FirstOrDefaultAsync();

        return result?.AvgRating;
    }

}