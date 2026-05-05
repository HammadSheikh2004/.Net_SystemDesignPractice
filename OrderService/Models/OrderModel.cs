using System.ComponentModel.DataAnnotations;

namespace OrderService.Models
{
    public class OrderModel
    {
        [Key]
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; }

    }
}
