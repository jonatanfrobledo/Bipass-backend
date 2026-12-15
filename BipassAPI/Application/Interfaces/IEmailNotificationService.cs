using Domain.Entities;

namespace Application.Interfaces
{
    public interface IEmailNotificationService
    {
        Task SendOrderConfirmationAsync(Order order);
    }
}