using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace NotificationService.Domain.DTOs
{
    public class NotificationMessage
    {
        [JsonPropertyName("to")]
        public string To { get; set; }
        [JsonPropertyName("subject")]
        public string? Subject { get; set; }
        [JsonPropertyName("message")]
        public string Message { get; set; }
        [JsonPropertyName("correlationId")]
        public string CorrelationId { get; set; }
    }
}
