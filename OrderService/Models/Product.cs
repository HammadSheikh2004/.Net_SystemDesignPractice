using System.ComponentModel.DataAnnotations;

namespace OrderService.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductCategory { get; set;  } = string.Empty;
        public decimal ProductPrice { get; set; }
        public int ProductQuantity { get; set; }
    }
}
