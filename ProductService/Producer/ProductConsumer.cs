
using Microsoft.EntityFrameworkCore;
using ProductService.DTOs;
using ProductService.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace ProductService.Producer
{
    public class ProductConsumer : BackgroundService
    {
        private readonly ConnectionFactory _connectionFactory;
        private readonly IServiceScopeFactory _scopeFactory;
        public ProductConsumer(IServiceScopeFactory scopeFactory)
        {
            _connectionFactory = new ConnectionFactory()
            {
                HostName = "localhost"
            };
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var connection = await _connectionFactory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();
            await channel.QueueDeclareAsync(
                queue:"ProductStockQueue",
                durable:true,
                exclusive:false,
                autoDelete:false,
                arguments:null
                );

            await channel.ExchangeDeclareAsync(
                exchange: "order-exchange",
                type: ExchangeType.Fanout
                );

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var data = JsonSerializer.Deserialize<BuyProductDTO>(json);
                if (data != null)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<MyDbContext>();

                    var product = await db.Products.Where(x => x.Id == data.ProductId).FirstOrDefaultAsync();
                    if (product != null && product.ProductQuantity >= data.Quantity)
                    {
                        product.ProductQuantity -= data.Quantity;
                        await db.SaveChangesAsync();

                        Console.WriteLine($"Stock update with Product ID => {product.Id}");
                    }
                }
                await Task.CompletedTask;
            };

            await channel.BasicConsumeAsync(
                queue: "ProductStockQueue",
                autoAck: true,
                consumer: consumer
            );
            await channel.QueueBindAsync(
                queue: "ProductStockQueue",
                exchange: "order-exchange",
                routingKey: ""
             );
        }
    }
}
