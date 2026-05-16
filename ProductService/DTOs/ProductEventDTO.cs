namespace ProductService.DTOs
{
    public class ProductEventDTO
    {
        public string EventType { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public decimal ProductPrice { get; set; }
        public string ProductName { get; set; } = string.Empty;
    }
}
