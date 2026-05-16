using Microsoft.EntityFrameworkCore;

namespace ProductService.Models
{
    public class MyDbContext : DbContext
    {
        public MyDbContext(DbContextOptions<MyDbContext> options) : base(options)
        {
            
        }
        public DbSet<ProductModel> Products { get; set; }
        public DbSet<ProductOutBoxMessage> OutboxMessages { get; set; }
    }
}
