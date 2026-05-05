using Microsoft.EntityFrameworkCore;

namespace OrderService.Models
{
    public class MyDbContext : DbContext
    {
        public MyDbContext(DbContextOptions<MyDbContext> options) : base(options)
        {
            
        }
        public DbSet<OrderModel> Orders { get; set; }
    }
}
