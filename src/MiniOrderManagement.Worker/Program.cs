using MiniOrderManagement.Infrastructure;
using MiniOrderManagement.Worker;
using MiniOrderManagement.Worker.RabbitMq;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var rabbitMqOptions =
    builder.Configuration.GetSection("RabbitMq").Get<RabbitMqOptions>() ?? new RabbitMqOptions();

builder.Services.AddSingleton(rabbitMqOptions);
builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddHostedService<OutboxPublisherWorker>();
builder.Services.AddHostedService<RabbitMqConsumerWorker>();

await builder.Build().RunAsync();
