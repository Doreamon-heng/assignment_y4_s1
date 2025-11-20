using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Models;

namespace ProductCrudApp.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Product> Products => Set<Product>();
        public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);
            mb.Entity<Product>().Property(p => p.Price).HasColumnType("decimal(18,2)");
            mb.Entity<Order>().Property(o => o.GrandTotal).HasColumnType("decimal(18,2)");
            mb.Entity<OrderItem>().Property(oi => oi.UnitPrice).HasColumnType("decimal(18,2)");
        }
    }
}
