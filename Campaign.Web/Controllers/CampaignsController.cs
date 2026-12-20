using Campaign.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notification.Shared.Data;
using Notification.Shared.Entities;
using CampaignEntity = Notification.Shared.Entities.Campaign;

namespace Campaign.Web.Controllers;

[ApiController]
[Route("campaigns")]
public class CampaignsController(NotificationDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CampaignDetail>> Create(CreateCampaignRequest request)
    {
        var typed = request.Recipients
            .Select(r => (Name: r.Name.Trim(), Email: r.Email.Trim().ToLowerInvariant()))
            .DistinctBy(r => r.Email)
            .ToList();
        var ids = request.RecipientIds.Distinct().ToList();

        if (typed.Count == 0 && ids.Count == 0)
            return BadRequest(new { error = "Cần ít nhất một người nhận (recipients hoặc recipientIds)." });

        var recipients = new List<Recipient>();

        if (ids.Count > 0)
        {
            var byId = await db.Recipients.Where(r => ids.Contains(r.Id)).ToListAsync();
            var missing = ids.Except(byId.Select(r => r.Id)).ToList();
            if (missing.Count > 0)
                return BadRequest(new { error = "Không tìm thấy một số recipientIds.", ids = missing });
            recipients.AddRange(byId);
        }

        if (typed.Count > 0)
        {
            var emails = typed.Select(t => t.Email).ToList();
            var byEmail = await db.Recipients.Where(r => emails.Contains(r.Email)).ToListAsync();
            foreach (var t in typed)
            {
                var recipient = byEmail.FirstOrDefault(r => r.Email == t.Email)
                    ?? new Recipient { Name = t.Name, Email = t.Email };
                recipients.Add(recipient);
            }
        }

        var campaign = new CampaignEntity
        {
            Name = request.Name.Trim(),
            Subject = request.Subject.Trim(),
            Content = request.Content,
            Deliveries = recipients
                .DistinctBy(r => r.Email)
                .Select(r => new Delivery { Recipient = r })
                .ToList()
        };

        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        var detail = await LoadDetail(campaign.Id);
        return CreatedAtAction(nameof(GetById), new { id = campaign.Id }, detail);
    }

    [HttpGet]
    public async Task<ActionResult<List<CampaignSummary>>> GetAll()
    {
        return await db.Campaigns.AsNoTracking()
            .OrderByDescending(c => c.Id)
            .Select(c => new CampaignSummary(
                c.Id, c.Name, c.Subject, c.Status, c.CreatedAt, c.StartedAt,
                new DeliveryCounts(
                    c.Deliveries.Count(),
                    c.Deliveries.Count(d => d.Status == DeliveryStatus.Pending),
                    c.Deliveries.Count(d => d.Status == DeliveryStatus.Sent),
                    c.Deliveries.Count(d => d.Status == DeliveryStatus.Failed))))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CampaignDetail>> GetById(int id)
    {
        var detail = await LoadDetail(id);
        return detail is null ? NotFound(new { error = "Không tìm thấy chiến dịch." }) : detail;
    }

    private Task<CampaignDetail?> LoadDetail(int id) =>
        db.Campaigns.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CampaignDetail(
                c.Id, c.Name, c.Subject, c.Content, c.Status, c.CreatedAt, c.StartedAt,
                new DeliveryCounts(
                    c.Deliveries.Count(),
                    c.Deliveries.Count(d => d.Status == DeliveryStatus.Pending),
                    c.Deliveries.Count(d => d.Status == DeliveryStatus.Sent),
                    c.Deliveries.Count(d => d.Status == DeliveryStatus.Failed))))
            .FirstOrDefaultAsync();
}
