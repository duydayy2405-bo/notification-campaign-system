using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Notification.Shared.Data;
using Notification.Shared.Entities;
using Notification.Shared.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Worker;

public class Worker(
    ILogger<Worker> logger,
    IServiceScopeFactory scopeFactory,
    IOptions<RabbitMqOptions> rabbitOptions,
    IOptions<WorkerOptions> workerOptions) : BackgroundService
{
    private readonly RabbitMqOptions _rabbit = rabbitOptions.Value;
    private readonly WorkerOptions _worker = workerOptions.Value;
    private readonly string _workerId = $"{Environment.MachineName}-{Environment.ProcessId}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _rabbit.Host,
            Port = _rabbit.Port,
            UserName = _rabbit.UserName,
            Password = _rabbit.Password
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: _rabbit.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        // Mỗi Worker chỉ giữ 1 job chưa xử lý xong => nhiều Worker sẽ chia đều job
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) => await HandleAsync(channel, ea, stoppingToken);

        // autoAck = false: chỉ xác nhận (ack) sau khi đã ghi kết quả vào database
        await channel.BasicConsumeAsync(
            queue: _rabbit.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("Worker {WorkerId} đang lắng nghe hàng đợi {Queue}", _workerId, _rabbit.QueueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Dừng bằng Ctrl+C
        }
    }

    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken ct)
    {
        try
        {
            var message = JsonSerializer.Deserialize<SendNotificationMessage>(ea.Body.Span);
            if (message is null)
            {
                logger.LogWarning("Message không hợp lệ, bỏ qua");
                await channel.BasicNackAsync(ea.DeliveryTag, false, false, ct);
                return;
            }

            await ProcessAsync(message, ct);
            await channel.BasicAckAsync(ea.DeliveryTag, false, ct);
        }
        catch (OperationCanceledException)
        {
            // Đang tắt: message chưa ack sẽ tự quay lại hàng đợi
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi xử lý job, đưa lại vào hàng đợi");
            try
            {
                await Task.Delay(2000, ct);
                await channel.BasicNackAsync(ea.DeliveryTag, false, true, ct);
            }
            catch (OperationCanceledException) { }
        }
    }

    private async Task ProcessAsync(SendNotificationMessage message, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();

        var delivery = await db.Deliveries
            .Include(d => d.Recipient)
            .FirstOrDefaultAsync(d => d.Id == message.DeliveryId, ct);

        if (delivery is null)
        {
            logger.LogWarning("Không tìm thấy delivery {Id}", message.DeliveryId);
            return;
        }

        // Tránh xử lý trùng nếu cùng một job bị gửi hai lần
        if (delivery.Status != DeliveryStatus.Pending)
        {
            logger.LogInformation("Delivery {Id} đã xử lý ({Status}), bỏ qua", delivery.Id, delivery.Status);
            return;
        }

        // Giả lập thời gian gửi
        await Task.Delay(Random.Shared.Next(_worker.MinDelayMs, _worker.MaxDelayMs), ct);
        var failed = Random.Shared.NextDouble() < _worker.FailureRate;

        delivery.AttemptCount++;
        delivery.WorkerId = _workerId;
        delivery.ProcessedAt = DateTime.UtcNow;

        if (failed)
        {
            delivery.Status = DeliveryStatus.Failed;
            delivery.LastError = "Simulated SMTP error: mailbox unavailable";
        }
        else
        {
            delivery.Status = DeliveryStatus.Sent;
            delivery.LastError = null;
        }

        await db.SaveChangesAsync(ct);

        // Hết Pending thì chiến dịch hoàn tất (kể cả còn job Failed)
        var hasPending = await db.Deliveries
            .AnyAsync(d => d.CampaignId == delivery.CampaignId && d.Status == DeliveryStatus.Pending, ct);

        if (!hasPending)
        {
            var campaign = await db.Campaigns.FirstAsync(c => c.Id == delivery.CampaignId, ct);
            if (campaign.Status == CampaignStatus.Running)
            {
                campaign.Status = CampaignStatus.Completed;
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Chiến dịch {Id} đã hoàn tất", campaign.Id);
            }
        }

        logger.LogInformation("[{WorkerId}] Delivery {Id} -> {Status} ({Email})",
            _workerId, delivery.Id, delivery.Status, delivery.Recipient.Email);
    }
}
