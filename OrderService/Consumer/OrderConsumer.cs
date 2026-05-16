using Microsoft.EntityFrameworkCore;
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
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ConnectionFactory _factory;

        public OrderConsumer(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;

            _factory = new ConnectionFactory()
            {
                HostName = "localhost",
                UserName = "guest",
                Password = "guest"
            };
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var connection = await _factory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();

            // =========================================
            // QUEUE DECLARE
            // =========================================

            await channel.QueueDeclareAsync(
                queue: "CustomerQueue",
                durable: true,
                exclusive: false,
                autoDelete: false
            );

            await channel.QueueDeclareAsync(
                queue: "ProductQueue",
                durable: true,
                exclusive: false,
                autoDelete: false
            );

            await channel.QueueDeclareAsync(
                queue: "OrderQueue",
                durable: true,
                exclusive: false,
                autoDelete: false
            );

            // =========================================
            // EXCHANGE DECLARE
            // =========================================

            await channel.ExchangeDeclareAsync(
                exchange: "customer-exchange",
                type: ExchangeType.Fanout
            );

            await channel.ExchangeDeclareAsync(
                exchange: "product-exchange",
                type: ExchangeType.Fanout
            );

            await channel.ExchangeDeclareAsync(
                exchange: "order-exchange",
                type: ExchangeType.Fanout
             );
            // =========================================
            // QUEUE BIND
            // =========================================

            await channel.QueueBindAsync(
                queue: "CustomerQueue",
                exchange: "customer-exchange",
                routingKey: ""
            );

            await channel.QueueBindAsync(
                queue: "ProductQueue",
                exchange: "product-exchange",
                routingKey: ""
            );
            await channel.QueueBindAsync(
                queue: "OrderQueue",
                exchange: "order-exchange",
                routingKey: ""
            );

            // =========================================
            // CUSTOMER CONSUMER
            // =========================================

            var customerConsumer = new AsyncEventingBasicConsumer(channel);

            customerConsumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());

                    var customerDTO =
                        JsonSerializer.Deserialize<CustomerEventDTO>(json);

                    if (customerDTO != null)
                    {
                        using var scope = _scopeFactory.CreateScope();

                        var db = scope.ServiceProvider
                            .GetRequiredService<MyDbContext>();

                        var customer = await db.Customers
                            .FirstOrDefaultAsync(x =>
                                x.CustomerId == customerDTO.CustomerId);

                        if (customer == null)
                        {
                            db.Customers.Add(new Customer
                            {
                                CustomerId = customerDTO.CustomerId,
                                CustomerName = customerDTO.CustomerName,
                                CustomerEmail = customerDTO.CustomerEmail
                            });
                        }
                        else
                        {
                            customer.CustomerName = customerDTO.CustomerName;
                            customer.CustomerEmail = customerDTO.CustomerEmail;
                        }

                        await db.SaveChangesAsync();

                        Console.WriteLine(
                            $"Customer Synced : {customerDTO.CustomerId}");
                    }

                    await channel.BasicAckAsync(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            };

            // =========================================
            // PRODUCT CONSUMER
            // =========================================

            var productConsumer = new AsyncEventingBasicConsumer(channel);

            productConsumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());

                    var productDTO =
                        JsonSerializer.Deserialize<ProductEventDTO>(json);

                    if (productDTO != null)
                    {
                        using var scope = _scopeFactory.CreateScope();

                        var db = scope.ServiceProvider
                            .GetRequiredService<MyDbContext>();

                        var product = await db.Products
                            .FirstOrDefaultAsync(x =>
                                x.ProductId == productDTO.ProductId);

                        if (product == null)
                        {
                            db.Products.Add(new Product
                            {
                                ProductId = productDTO.ProductId,
                                ProductName = productDTO.ProductName,
                                ProductPrice = productDTO.ProductPrice,
                                ProductCategory = productDTO.ProductCategory,
                                ProductQuantity = productDTO.ProductQuantity
                            });
                        }
                        else
                        {
                            product.ProductName = productDTO.ProductName;
                            product.ProductPrice = productDTO.ProductPrice;
                            product.ProductQuantity = productDTO.ProductQuantity;
                        }

                        await db.SaveChangesAsync();

                        Console.WriteLine(
                            $"Product Synced : {productDTO.ProductId}");
                    }

                    await channel.BasicAckAsync(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            };

            // =========================================
            // ORDER CONSUMER
            // =========================================

            var orderConsumer = new AsyncEventingBasicConsumer(channel);

            orderConsumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());

                    var orderDTO =
                        JsonSerializer.Deserialize<OrderDTO>(json);

                    if (orderDTO != null)
                    {
                        using var scope = _scopeFactory.CreateScope();

                        var db = scope.ServiceProvider
                            .GetRequiredService<MyDbContext>();

                        db.Orders.Add(new OrderModel
                        {
                            ProductId = orderDTO.ProductId,
                            CustomerId = orderDTO.CustomerId,
                            Quantity = orderDTO.Quantity,
                            CreatedAt = orderDTO.CreatedAt
                        });

                        await db.SaveChangesAsync();

                        Console.WriteLine(
                            $"Order Saved : {orderDTO.ProductId}");
                    }

                    await channel.BasicAckAsync(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            };

            // =========================================
            // START CONSUMING
            // =========================================

            await channel.BasicConsumeAsync(
                queue: "CustomerQueue",
                autoAck: false,
                consumer: customerConsumer
            );

            await channel.BasicConsumeAsync(
                queue: "ProductQueue",
                autoAck: false,
                consumer: productConsumer
            );

            await channel.BasicConsumeAsync(
                queue: "OrderQueue",
                autoAck: false,
                consumer: orderConsumer
            );

            // =========================================
            // KEEP SERVICE ALIVE
            // =========================================

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}