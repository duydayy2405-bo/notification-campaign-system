namespace Notification.Shared.Entities;

public enum DeliveryStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}

public class Delivery
{
    public int Id { get; set; }

    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;

    public int RecipientId { get; set; }
    public Recipient Recipient { get; set; } = null!;

    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public string? WorkerId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
