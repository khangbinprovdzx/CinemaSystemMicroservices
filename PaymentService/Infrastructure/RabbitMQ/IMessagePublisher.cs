using System.Threading.Tasks;

namespace PaymentService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// Interface định nghĩa các phương thức publish message lên RabbitMQ
    /// </summary>
    public interface IMessagePublisher
    {
        /// <summary>
        /// Publish message với routing key
        /// </summary>
        Task PublishAsync<T>(T message, string routingKey) where T : class;

        /// <summary>
        /// Publish message với routing key và correlationId
        /// </summary>
        Task PublishAsync<T>(T message, string routingKey, string correlationId) where T : class;
    }
}
