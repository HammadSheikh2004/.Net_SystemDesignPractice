using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using ProductService.CustomGenericClass;
using ProductService.DTOs;
using ProductService.Models;
using ProductService.Producer;
using ProductService.Service;
using System.Net.Http;
using System.Text.Json;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace ProductService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly MyDbContext _context;
        private readonly IDistributedCache _cache;
        private readonly ICacheService _cacheService;
        private readonly ProductMessageBroker _broker;
        private readonly ProductPublisher _publisher;
        public ProductController(MyDbContext context, IDistributedCache cache, ICacheService cacheService, ProductMessageBroker broker, ProductPublisher productPublisher)
        {
            _context = context;
            _cache = cache;
            _cacheService = cacheService;
            _broker = broker;
            _publisher = productPublisher;
        }

        [HttpGet("GetProducts")]
        public async Task<IEnumerable<ProductModel>> GetProducts()
        {
            string cacheKey = "GetProducts";
            
            await _cacheService.GetDataAsync<List<ProductModel>>(cacheKey);
            
            var products = await _context.Products.ToListAsync();
            
            await _cacheService.SetDataAsync<List<ProductModel>>(
                cacheKey,
                products
                );

            return products;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ProductModel>> GetProduct(int id)
        {
            string cacheKey = $"GetProduct_{id}";
            await _cacheService.GetDataAsync<ProductModel>(cacheKey);
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            await _cacheService.SetDataAsync<ProductModel>(
                cacheKey,
                product
                );
            return product;   
        }

        [HttpGet("category/{cat}")]
        public async Task<ActionResult<List<ProductModel>>> GetCategory(string cat)
        {
            string cacheKey = $"GetCategory_{cat}";
            await _cacheService.GetDataAsync<ProductModel>(cacheKey);
            var product = await _context.Products
                .AsNoTracking().Where(x => x.ProductCategory == cat).ToListAsync();

            if (!product.Any()) 
                return BadRequest(new {message = "Category Not Found!"});

            await _cacheService.SetDataAsync<List<ProductModel>>(
                cacheKey,
                product
                );
            return product;
        }

        [HttpPost("CreateProduct")]
        public async Task<ActionResult> CreateProduct(List<ProductModel> products)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                await _context.Products.AddRangeAsync(products);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Cache cleanup (optimized)
                await _cacheService.DeleteDataAsync<ProductModel>("GetProducts");

                var categories = products.Select(x => x.ProductCategory).Distinct();
                foreach (var cat in categories)
                {
                    await _cacheService.DeleteDataAsync<ProductModel>($"GetCategory_{cat}");
                }

                return Ok(new { message = "Products inserted successfully!" });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        [HttpGet]
        public async Task<ActionResult<PagedResponse<ProductModel>>> GetProducts([FromQuery] ProductQueryParameters queryParameters)
        {
            var products = _context.Products.AsQueryable();
            if (!string.IsNullOrEmpty(queryParameters.Search))
            {
                products = products.Where(p =>
                    p.ProductName.Contains(queryParameters.Search) ||
                    p.ProductCategory.Contains(queryParameters.Search));
            }

            products = queryParameters.SortBy?.ToLower() switch
            {
                "name" => queryParameters.SortOrder == "desc"
                    ? products.OrderByDescending(p => p.ProductName)
                    : products.OrderBy(p => p.ProductName),

                "price" => queryParameters.SortOrder == "desc"
                    ? products.OrderByDescending(p => p.ProductPrice)
                    : products.OrderBy(p => p.ProductPrice),

                _ => products.OrderBy(p => p.Id)
            };

            var totalRecords = await products.CountAsync();
            var totalPages = (int)Math.Ceiling(totalRecords / (double)queryParameters.PageSize);
            var pagedProducts = await products
                .Skip((queryParameters.PageNumber - 1) * queryParameters.PageSize)
                .Take(queryParameters.PageSize)
                .ToListAsync();
            var response = new PagedResponse<ProductModel>
            {
                Data = pagedProducts,
                PageNumber = queryParameters.PageNumber,
                PageSize = queryParameters.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
            return Ok(response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, ProductModel product)
        {
            try
            {
                if (id != product.Id) return BadRequest(new {message = "Product Not Update!"});
                _context.Entry(product).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                await _cacheService.DeleteDataAsync<ProductModel>("GetProducts");
                await _cacheService.DeleteDataAsync<ProductModel>($"GetProduct_{product.Id}");
                await _cacheService.DeleteDataAsync<ProductModel>($"GetCategory_{product.ProductCategory}");
                return Ok(new { message = "Data update successfully!" });
            }
            catch (Exception)
            {

                throw;
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null) return NotFound(new {message = "Product is not Found!"});
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                await _cacheService.DeleteDataAsync<ProductModel>("GetProducts");
                await _cacheService.DeleteDataAsync<ProductModel>($"GetProduct_{product.Id}");
                await _cache.RemoveAsync($"GetCategory_{product.ProductCategory}");
                return Ok(new { message = "Data successfully Delete!" });
            }
            catch (Exception)
            {
                throw;
            }
        }

        [HttpPost("buy-product")]
        public async Task<IActionResult> BuyProduct(BuyProductDTO buyProductDTO)
        {
            // Optional: validation
            var product = await _context.Products
                .FirstOrDefaultAsync(x => x.Id == buyProductDTO.ProductId);

            if (product == null)
                return NotFound("Product not found");

            if (product.ProductQuantity < buyProductDTO.Quantity)
                return BadRequest("Not enough stock");

            var eventData = new ProductEventDTO
            {
                EventType = "Created",
                ProductId = product.Id,
                ProductName = product.ProductName,
                ProductPrice = product.ProductPrice
            };
            await _publisher.ProductPub(eventData);
            await _context.OutboxMessages.AddAsync(new ProductOutBoxMessage
            {
                Payload = JsonSerializer.Serialize(eventData),
                EventType = "Created",
                IsPublished = false,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            await _broker.SendOrder(new BuyProductDTO
            {
                ProductId = buyProductDTO.ProductId,
                CustomerId = buyProductDTO.CustomerId,
                Quantity = buyProductDTO.Quantity,
                CreatedAt = DateTime.UtcNow
            });

            return Ok("Order Message Sent to RabbitMQ!");
        }
    }
}
