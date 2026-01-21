using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NotificationService.Domain.Interfaces
{
    public interface IEmailService
    {
        Task SendProfileMailAsync(string to, string subject, string message);
        Task SendAuthMailAsync(string to, string subject, string message);

    }
}
