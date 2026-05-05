using Microsoft.EntityFrameworkCore;
using OrderService.Consumer;
using OrderService.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi();

var connection = builder.Configuration.GetConnectionString("MyConn");
builder.Services.AddDbContext<MyDbContext>(opt => opt.UseNpgsql(connection));

builder.Services.AddHostedService<OrderConsumer>();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
