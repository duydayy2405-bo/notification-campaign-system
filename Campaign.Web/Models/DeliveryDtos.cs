using Notification.Shared.Entities;

namespace Campaign.Web.Models;

public record DeliveryItem(
    int Id, int RecipientId, string RecipientName, string RecipientEmail,
    DeliveryStatus Status, int AttemptCount, string? LastError, string? WorkerId,
    DateTime CreatedAt, DateTime? ProcessedAt);

public record DeliveryPage(
    int CampaignId, int Page, int PageSize, int TotalItems, int TotalPages,
    List<DeliveryItem> Items);
