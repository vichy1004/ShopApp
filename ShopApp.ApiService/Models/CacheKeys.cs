public static class CacheKeys
{
    public static string ProductList() => "products:all";
    public static string Product(int id) => $"product:{id}";
    public static string AvgRating(int id) => $"product:{id}:avg-rating";
}