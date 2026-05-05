
using Microsoft.AspNetCore.Connections;
using OrderService.DTO;
using OrderService.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace OrderService.Consumer
{
    public class OrderConsumer : BackgroundService
    {
        private readonly ConnectionFactory _factory;
        private readonly IServiceScopeFactory _scopeFactory;
        public OrderConsumer(IServiceScopeFactory scopeFactory)
        {
            _factory = new ConnectionFactory()
            {
                HostName = "localhost",
            };
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var connection = await _factory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();
            await channel.QueueDeclareAsync(
                queue: "OrderQueue",
                durable: true,
                exclusive: false,
                autoDelete:false,
                arguments:null
                );
            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var orderDTO = JsonSerializer.Deserialize<OrderDTO>(json);
                if (orderDTO != null)
                {
                    using var scope = _scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<MyDbContext>();
                    var order = new OrderModel
                    {
                        ProductId = orderDTO.ProductId,
                        CustomerId = orderDTO.CustomerId,
                        Quantity = orderDTO.Quantity,
                        CreatedAt = orderDTO.CreatedAt,
                    };
                    db.Orders.Add(order);
                    await db.SaveChangesAsync();
                    Console.WriteLine($"Order Saved with Prodcut Id = ${order.ProductId}");
                }
                
                await Task.CompletedTask;
            };

            await channel.BasicConsumeAsync(
                queue:"OrderQueue",
                autoAck:true,
                consumer:consumer
                );
        }
    }
}
