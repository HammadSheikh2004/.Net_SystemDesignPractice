namespace CustomerService.DTO
{
    public class CustomerEventDTO
    {
        public string EventType { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
    }
}
