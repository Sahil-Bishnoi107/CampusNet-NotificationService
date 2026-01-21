using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NotificationService.Application.DTOs
{
    public class NotificationMessage
    {
        public string To { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public string CorrelationId { get; set; }
    }
}
