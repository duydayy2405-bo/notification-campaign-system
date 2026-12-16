namespace Notification.Shared.Entities;

public class Recipient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Delivery> Deliveries { get; set; } = new();
}
