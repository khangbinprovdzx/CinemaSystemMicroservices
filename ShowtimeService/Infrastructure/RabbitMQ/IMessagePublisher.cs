using System.Threading.Tasks;

namespace ShowtimeService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// Interface định nghĩa chức năng publish message lên RabbitMQ.
    /// </summary>
    public interface IMessagePublisher
    {
        /// <summary>
        /// Publish message với routing key (tự tạo correlationId).
        /// </summary>
        Task PublishAsync<T>(T message, string routingKey) where T : class;

        /// <summary>
        /// Publish message với routing key và correlationId được chỉ định.
        /// </summary>
        Task PublishAsync<T>(T message, string routingKey, string correlationId) where T : class;
    }
}