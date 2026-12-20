using Campaign.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notification.Shared.Data;
using Notification.Shared.Entities;

namespace Campaign.Web.Controllers;

[ApiController]
[Route("recipients")]
public class RecipientsController(NotificationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RecipientDto>>> GetAll([FromQuery] string? q)
    {
        var query = db.Recipients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var key = q.Trim().ToLowerInvariant();
            query = query.Where(r => r.Email.Contains(key) || r.Name.ToLower().Contains(key));
        }

        return await query
            .OrderBy(r => r.Id)
            .Take(200)
            .Select(r => new RecipientDto(r.Id, r.Name, r.Email))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<RecipientDto>> Create(RecipientInput input)
    {
        var email = input.Email.Trim().ToLowerInvariant();

        if (await db.Recipients.AnyAsync(r => r.Email == email))
            return Conflict(new { error = "Email đã tồn tại." });

        var recipient = new Recipient { Name = input.Name.Trim(), Email = email };
        db.Recipients.Add(recipient);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created,
            new RecipientDto(recipient.Id, recipient.Name, recipient.Email));
    }
}
