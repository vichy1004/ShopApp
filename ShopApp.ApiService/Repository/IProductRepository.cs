public interface IProductRepository
{
    Task<IEnumerable<ProductModel>> GetAllAsync();
    Task<ProductModel> AddAsync(ProductDTO dto);
    Task<double?> GetAvgRatingAsync(int id);
}