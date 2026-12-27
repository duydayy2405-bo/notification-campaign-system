namespace Notification.Shared.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string QueueName { get; set; } = "notifications.send";
}

// Nội dung mỗi job trong hàng đợi: Worker dùng DeliveryId để biết gửi cho ai
public record SendNotificationMessage(int DeliveryId, int CampaignId);
