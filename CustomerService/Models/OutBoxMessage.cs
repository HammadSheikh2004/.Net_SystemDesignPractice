using System.ComponentModel.DataAnnotations;

namespace CustomerService.Models
{
    public class OutBoxMessage
    {
        [Key]
        public int OutBoxId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public bool IsPublished { get; set; }
        public int RetryCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
    }
}
