using System.Text.Json;
using StackExchange.Redis;

public class CachedProductRepository : IProductRepository
{
    private readonly IProductRepository _inner;
    private readonly IDatabase _cache;
    private readonly ILogger<CachedProductRepository> _logger;

    private static string ListCacheKey() => "products:all";
    private static string CacheKey(int id) => $"product:{id}";

    public CachedProductRepository(
        IProductRepository inner,
        IConnectionMultiplexer redis,
        ILogger<CachedProductRepository> logger)
    {
        _inner = inner;
        _cache = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<IEnumerable<ProductModel>> GetAllAsync()
    {
        var cached = await _cache.StringGetAsync(ListCacheKey());
        if (cached.HasValue)
        {
            _logger.LogInformation("Cache HIT — products:all");
            return JsonSerializer.Deserialize<List<ProductModel>>(cached.ToString())!;
        }

        _logger.LogInformation("Cache MISS — products:all");
        var data = await _inner.GetAllAsync();

        await _cache.StringSetAsync(
            ListCacheKey(),
            JsonSerializer.Serialize(data),
            expiry: TimeSpan.FromMinutes(5));

        return data;
    }

    public async Task<ProductModel> AddAsync(ProductDTO dto)
    {
        var result = await _inner.AddAsync(dto);

        // invalida la lista dopo ogni aggiunta
        await _cache.KeyDeleteAsync(ListCacheKey());

        return result;
    }

    public async Task<double?> GetAvgRatingAsync(int id)
    {
        var val = await _cache.StringGetAsync(CacheKeys.AvgRating(id));

        if (!val.HasValue)
        {
            _logger.LogInformation("Cache MISS — avg-rating prodotto {Id}", id);

            var avg = await _inner.GetAvgRatingAsync(id);

            if (avg is not null)
            {
                await _cache.StringSetAsync(
                    CacheKeys.AvgRating(id),
                    avg.Value.ToString("F2"),
                    expiry: TimeSpan.FromMinutes(10));
            }

            return avg;
        }

        _logger.LogInformation("Cache HIT — avg-rating prodotto {Id}", id);
        return double.Parse(val.ToString());
    }
}