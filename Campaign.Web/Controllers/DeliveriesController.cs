using Campaign.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notification.Shared.Data;
using Notification.Shared.Entities;

namespace Campaign.Web.Controllers;

[ApiController]
[Route("campaigns/{id:int}/deliveries")]
public class DeliveriesController(NotificationDbContext db) : ControllerBase
{
    // GET /campaigns/1/deliveries?status=Failed&page=1&pageSize=20
    [HttpGet]
    public async Task<ActionResult<DeliveryPage>> GetDeliveries(
        int id,
        [FromQuery] DeliveryStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!await db.Campaigns.AnyAsync(c => c.Id == id, ct))
            return NotFound(new { error = "Không tìm thấy chiến dịch." });

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Deliveries.AsNoTracking().Where(d => d.CampaignId == id);
        if (status.HasValue)
            query = query.Where(d => d.Status == status.Value);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(d => d.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DeliveryItem(
                d.Id, d.RecipientId, d.Recipient.Name, d.Recipient.Email,
                d.Status, d.AttemptCount, d.LastError, d.WorkerId,
                d.CreatedAt, d.ProcessedAt))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new DeliveryPage(id, page, pageSize, total, totalPages, items);
    }
}
