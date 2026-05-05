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

        await channel.QueueDeclareAsync(
                queue:"OrderQueue",
                durable:true,
                exclusive:false,
                autoDelete:false,
                arguments:null
            );

        var message = JsonSerializer.Serialize(dto);
        var body = Encoding.UTF8.GetBytes(message);
        var props = new BasicProperties();

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "OrderQueue",
            mandatory: false,
            basicProperties: props,
            body: body
        );

        Console.WriteLine("ProductService => Message Sent");


    }

    

}




    