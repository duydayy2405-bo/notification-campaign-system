using Campaign.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notification.Shared.Data;
using Notification.Shared.Entities;
using Notification.Shared.Messaging;

namespace Campaign.Web.Controllers;

[ApiController]
[Route("campaigns")]
public class CampaignActionsController(NotificationDbContext db, NotificationPublisher publisher) : ControllerBase
{
    [HttpPost("{id:int}/start")]
    public async Task<IActionResult> Start(int id, CancellationToken ct)
    {
        var campaign = await db.Campaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campaign is null)
            return NotFound(new { error = "Không tìm thấy chiến dịch." });

        if (campaign.Status != CampaignStatus.Draft)
            return Conflict(new { error = $"Chiến dịch đang ở trạng thái {campaign.Status}, chỉ chiến dịch Draft mới start được." });

        var pendingIds = await db.Deliveries
            .Where(d => d.CampaignId == id && d.Status == DeliveryStatus.Pending)
            .Select(d => d.Id)
            .ToListAsync(ct);

        if (pendingIds.Count == 0)
            return BadRequest(new { error = "Chiến dịch không có thông báo nào ở trạng thái Pending." });

        // Đánh dấu Running trước khi publish để Worker không ghi đè trạng thái sau này
        campaign.Status = CampaignStatus.Running;
        campaign.StartedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        try
        {
            await publisher.PublishAsync(pendingIds.Select(d => new SendNotificationMessage(d, id)), ct);
        }
        catch (Exception ex)
        {
            // Publish lỗi: trả chiến dịch về Draft để có thể start lại
            campaign.Status = CampaignStatus.Draft;
            campaign.StartedAt = null;
            await db.SaveChangesAsync(CancellationToken.None);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "Không gửi được job vào RabbitMQ.", detail = ex.Message });
        }

        return Accepted(new { campaignId = id, status = campaign.Status, queued = pendingIds.Count });
    }
}
