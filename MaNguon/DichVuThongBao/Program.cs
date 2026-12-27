
using DichVuThongBao.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHostedService<RabbitMqConsumerService>();

var app = builder.Build();

app.MapGet("/", () => "Notification Service is running.");

app.Run();
