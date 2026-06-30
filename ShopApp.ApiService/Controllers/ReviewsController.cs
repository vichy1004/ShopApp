using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MassTransit;
using Elsa.MassTransit.Events;

[Route("api/[controller]")]
[ApiController]
public class ReviewsController : ControllerBase
{
    private readonly IReviewRepository _reviews;
    private readonly IPublishEndpoint _publish;

    public ReviewsController(IReviewRepository reviews, IPublishEndpoint publish)
    {
        _reviews = reviews;
        _publish = publish;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Review>>> GetAll()
    {
        var list = await _reviews.GetAllAsync();
        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<Review>> Add(ReviewDTO review)
    {
        var r = new Review
        {
            Id = ObjectId.GenerateNewId().ToString(),
            ProductId = review.ProductId,
            Text = review.Text,
            Rating = review.Rating
        };

        await _reviews.AddAsync(r);

        // MassTransit gestisce formato envelope + routing
        await _publish.Publish(new ReviewAddedEvent
        {
            ProductId = review.ProductId,
            Rating = review.Rating
        });

        return CreatedAtAction(nameof(Add), new { id = r.Id }, r);
    }
}