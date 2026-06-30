public static class ModelsExtensions
{
    public static ProductModel ToProductModel(this Product item)
    {
        return new ProductModel()
        {
            Id = item.Id,
            Name = item.Name
        };
    }
}