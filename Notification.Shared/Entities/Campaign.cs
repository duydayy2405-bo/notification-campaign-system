namespace Notification.Shared.Entities;

public enum CampaignStatus
{
    Draft = 0,
    Running = 1,
    Completed = 2
}

public class Campaign
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }

    public List<Delivery> Deliveries { get; set; } = new();
}
