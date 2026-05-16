using Microsoft.EntityFrameworkCore;
using ProductService.Models;
using ProductService.Producer;
using ProductService.Service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MyConn"))
    .LogTo(Console.WriteLine, LogLevel.Information));

builder.Services.AddStackExchangeRedisCache(options =>
{
    var redisConfig = builder.Configuration.GetConnectionString("Redis");
    options.Configuration = redisConfig;
});
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddScoped<ProductMessageBroker>();
builder.Services.AddScoped<ProductPublisher>();
builder.Services.AddHostedService<ProductConsumer>();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.UseSwagger();
app.UseSwaggerUI();

app.Run();
