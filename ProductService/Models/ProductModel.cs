using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ProductService.Models
{
    [Index(nameof(ProductCategory))]
    public class ProductModel
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string ProductName { get; set; } = string.Empty;
        [Required]
        public string ProductCategory { get; set; } = string.Empty;
        [Required]
        public decimal ProductPrice { get; set; }
        [Required]
        public int ProductQuantity { get; set; }
        [Required]
        public int CustomerId { get; set; }
    }
}
