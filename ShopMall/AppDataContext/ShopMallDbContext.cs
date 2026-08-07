using Microsoft.EntityFrameworkCore;
using ShopMall.Models;

namespace ShopMall.AppDataContext
{
    public class ShopMallDbContext : DbContext
    {
        public ShopMallDbContext(DbContextOptions<ShopMallDbContext> options)
        : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<FlashSale> FlashSales { get; set;}
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
    }
}