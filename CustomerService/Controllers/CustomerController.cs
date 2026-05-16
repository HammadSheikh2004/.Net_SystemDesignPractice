using CustomerService.DTO;
using CustomerService.Models;
using CustomerService.Producer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CustomerService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomerController : ControllerBase
    {
        private readonly CustomerDbContext _context;
        private readonly CustomerPublisher _publisher;
        public CustomerController(CustomerDbContext context, CustomerPublisher publisher)
        {
            this._context = context;
            this._publisher = publisher;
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
                var eventData = new CustomerEventDTO
                {
                    EventType = "Created",
                    CustomerId = customer.CustomerId,
                    CustomerName = customer.CustomerName,
                    CustomerEmail = customer.CustomerEmail,
                };
                await _context.OutBoxes.AddAsync(new OutBoxMessage
                {
                    Payload = JsonSerializer.Serialize(eventData),
                    EventType = "Created",
                    IsPublished = false,
                    CreatedAt = DateTime.UtcNow,
                    ProcessedAt = DateTime.UtcNow,
                    RetryCount = 1
                });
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
