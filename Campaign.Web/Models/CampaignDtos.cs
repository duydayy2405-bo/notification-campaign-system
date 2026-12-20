using System.ComponentModel.DataAnnotations;
using Notification.Shared.Entities;

namespace Campaign.Web.Models;

public class RecipientInput
{
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(320)]
    public string Email { get; set; } = string.Empty;
}

public class CreateCampaignRequest
{
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    // Nhập người nhận mới (hoặc người đã có, trùng email sẽ dùng lại)
    public List<RecipientInput> Recipients { get; set; } = new();

    // Chọn người nhận đã có sẵn trong hệ thống
    public List<int> RecipientIds { get; set; } = new();
}

public record RecipientDto(int Id, string Name, string Email);

public record DeliveryCounts(int Total, int Pending, int Sent, int Failed);

public record CampaignSummary(
    int Id, string Name, string Subject, CampaignStatus Status,
    DateTime CreatedAt, DateTime? StartedAt, DeliveryCounts Counts);

public record CampaignDetail(
    int Id, string Name, string Subject, string Content, CampaignStatus Status,
    DateTime CreatedAt, DateTime? StartedAt, DeliveryCounts Counts);
