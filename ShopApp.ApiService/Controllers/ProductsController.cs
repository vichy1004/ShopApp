using Microsoft.AspNetCore.Mvc;


[Route("api/[controller]")]
[ApiController]
public class ProductsController : ControllerBase
{
    private readonly ILogger<ProductsController> _logger;
    private readonly IProductRepository _repo;

    public ProductsController(
        ILogger<ProductsController> logger,
        IProductRepository repo)
    {
        _logger = logger;
        _repo = repo;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductModel>>> GetAll()
    {
        var data = await _repo.GetAllAsync();
        return Ok(data);
    }

    [HttpPost]
    public async Task<ActionResult<ProductModel>> Add(ProductDTO dto)
    {
        try
        {
            var result = await _repo.AddAsync(dto);
            return CreatedAtAction(nameof(Add), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            return Problem(ex.Message);
        }
    }

    [HttpGet("{id}/avg-rating")]
    public async Task<ActionResult<double>> GetAvgRating(int id)
    {
        var avg = await _repo.GetAvgRatingAsync(id);
        if (avg is null)
            return NotFound("Nessuna recensione trovata per questo prodotto");

        return Ok(avg);
    }
}