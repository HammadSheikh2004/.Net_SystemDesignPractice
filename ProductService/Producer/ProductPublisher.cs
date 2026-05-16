using ProductService.DTOs;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace ProductService.Producer
{
    public class ProductPublisher
    {
        private readonly ConnectionFactory _connectionFactory;
        public ProductPublisher()
        {
            _connectionFactory = new ConnectionFactory()
            {
                HostName = "localhost",
            };
        }
        public async Task ProductPub(ProductEventDTO productEvent)
        {
            var connection = await _connectionFactory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: "ProductQueue",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            await channel.ExchangeDeclareAsync(
                exchange: "product-exchange",
                type: ExchangeType.Fanout
            );

            var message = JsonSerializer.Serialize(productEvent);
            var body = Encoding.UTF8.GetBytes(message);

            var prop = new BasicProperties
            {
                Persistent = true
            };

            await channel.BasicPublishAsync(
                exchange: "product-exchange",
                routingKey: "ProductQueue",
                basicProperties: prop,
                mandatory: false,
                body: body
            );
        }

    }
}
