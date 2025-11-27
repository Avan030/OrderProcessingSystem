using OrderSystem.Models;

namespace OrderSystem.Services
{
    public interface IEventPublisher
    {
        Task PublishOrderCreatedAsync(Order order);
    }
}
