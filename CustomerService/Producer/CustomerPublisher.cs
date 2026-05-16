using CustomerService.DTO;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace CustomerService.Producer
{
    public class CustomerPublisher
    {
        private readonly ConnectionFactory _connectionFactory;
        public CustomerPublisher()
        {
            _connectionFactory = new ConnectionFactory()
            {
                HostName = "localhost",
            };
        }
        public async Task CustomerPub(CustomerEventDTO customer)
        {
            var connection = await _connectionFactory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: "CustomerQueue",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            await channel.ExchangeDeclareAsync(
                exchange: "customer-exchange",
                type: ExchangeType.Fanout
            );

            var message = JsonSerializer.Serialize(customer);
            var body = Encoding.UTF8.GetBytes(message);

            var prop = new BasicProperties
            {
                Persistent = true
            };

            await channel.BasicPublishAsync(
                exchange: "customer-exchange",
                routingKey: "CustomerQueue",
                basicProperties: prop,
                mandatory:false,
                body: body
            );
        }
    }
}
