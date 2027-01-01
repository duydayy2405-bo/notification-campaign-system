using Microsoft.EntityFrameworkCore;
using Notification.Shared.Data;
using Notification.Shared.Messaging;
using Notification.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<WorkerOptions>(builder.Configuration.GetSection("Worker"));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
