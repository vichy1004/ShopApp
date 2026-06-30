using Microsoft.EntityFrameworkCore;

public class ShopAppContext : DbContext
{
    public ShopAppContext() {}

    public ShopAppContext(DbContextOptions<ShopAppContext> options) : base(options){}

    public DbSet<Product> Products => Set<Product>();
}