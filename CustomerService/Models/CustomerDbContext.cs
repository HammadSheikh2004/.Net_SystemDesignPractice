using Microsoft.EntityFrameworkCore;

namespace CustomerService.Models
{
    public class CustomerDbContext : DbContext
    {
        public CustomerDbContext(DbContextOptions<CustomerDbContext> options) : base(options)
        {
            
        }
        public DbSet<CustomerModel> Customers { get; set; }
        public DbSet<OutBoxMessage> OutBoxes { get; set; }
    }
}
