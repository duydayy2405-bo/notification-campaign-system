using Microsoft.EntityFrameworkCore;
using Notification.Shared.Entities;

namespace Notification.Shared.Data;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options)
        : base(options) { }

    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Recipient> Recipients => Set<Recipient>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Campaign>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(300).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Recipient>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(320).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Delivery>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.WorkerId).HasMaxLength(100);
            e.HasIndex(x => new { x.CampaignId, x.Status });
            e.HasIndex(x => new { x.CampaignId, x.RecipientId }).IsUnique();

            e.HasOne(x => x.Campaign)
             .WithMany(c => c.Deliveries)
             .HasForeignKey(x => x.CampaignId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Recipient)
             .WithMany(r => r.Deliveries)
             .HasForeignKey(x => x.RecipientId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
