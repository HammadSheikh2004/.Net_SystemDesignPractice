using CustomerService.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CustomerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomerController : ControllerBase
    {
        private readonly CustomerDbContext _context;
        public CustomerController(CustomerDbContext context)
        {
            this._context = context;
        }
        [HttpGet("GetCustomer")]
        public async Task<IEnumerable<CustomerModel>> GetCustomer()
        {
            return await _context.Customers.ToListAsync();
        }
        [HttpPost("CreateCustomer")]
        public async Task<ActionResult<CustomerModel>> CreateCustomer(CustomerModel customer)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Customers.AddAsync(customer);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                var data = new
                {
                    CustomerId = customer.CustomerId,
                    CustomerName = customer.CustomerName,
                    CustomerEmail = customer.CustomerEmail
                };
                return Ok(new { message = "Created Successfully!", data });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
