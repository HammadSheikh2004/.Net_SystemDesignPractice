using System.ComponentModel.DataAnnotations;

namespace ProductService.Models
{
    public class ProductOutBoxMessage
    {
        [Key]
        public int ProductOutBoxId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public bool IsPublished { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
