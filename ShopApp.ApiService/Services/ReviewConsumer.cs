using MassTransit;
using MongoDB.Driver;
using StackExchange.Redis;
using Elsa.MassTransit.Events;

public class ReviewConsumer : IConsumer<ReviewAddedEvent>
{
    private readonly IMongoCollection<Review> _reviews;
    private readonly IDatabase _cache;
    private readonly ILogger<ReviewConsumer> _logger;

    public ReviewConsumer(
        IMongoDatabase mongo,
        IConnectionMultiplexer redis,
        ILogger<ReviewConsumer> logger)
    {
        _reviews = mongo.GetCollection<Review>("reviews");
        _cache = redis.GetDatabase();
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReviewAddedEvent> context)
    {
        var evt = context.Message;

        _logger.LogInformation(
            "Evento ricevuto — ProductId: {ProductId}, Rating: {Rating}",
            evt.ProductId, evt.Rating);

        var avg = await _reviews
            .Aggregate()
            .Match(r => r.ProductId == evt.ProductId)
            .Group(r => r.ProductId, g => new
            {
                AvgRating = g.Average(r => r.Rating)
            })
            .FirstOrDefaultAsync(context.CancellationToken);

        if (avg is not null)
        {
            _logger.LogInformation(
                "Media rating prodotto {ProductId}: {Avg}",
                evt.ProductId, avg.AvgRating);

            await _cache.StringSetAsync(
                CacheKeys.AvgRating(evt.ProductId),
                avg.AvgRating.ToString("F2"),
                expiry: TimeSpan.FromHours(1));
        }

        await _cache.KeyDeleteAsync(CacheKeys.Product(evt.ProductId));
        await _cache.KeyDeleteAsync(CacheKeys.ProductList());
    }
}