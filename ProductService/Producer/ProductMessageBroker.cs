using ProductService.DTOs;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

public class ProductMessageBroker 
{
    private readonly ConnectionFactory _connectionFactory;

    public ProductMessageBroker(IServiceScopeFactory scopeFactory)
    {
        _connectionFactory = new ConnectionFactory
        {
            HostName = "localhost"
        };
    }

    public async Task SendOrder(BuyProductDTO dto)
    {
        var connection = await _connectionFactory.CreateConnectionAsync();

        using var channel = await connection.CreateChannelAsync();

        // EXCHANGE
        await channel.ExchangeDeclareAsync(
            exchange: "order-exchange",
            type: ExchangeType.Fanout
        );

        var message = JsonSerializer.Serialize(dto);

        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(
            exchange: "order-exchange",
            routingKey: "",
            body: body
        );

        Console.WriteLine("Order Published");
    }



}




    