using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Data;

public sealed class NewsletterDbContext(DbContextOptions<NewsletterDbContext> options)
    : DbContext(options)
{
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<Newsletter> Newsletters => Set<Newsletter>();
    public DbSet<DeliveryRecord> DeliveryRecords => Set<DeliveryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Subscriber>()
            .HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Subscriber>()
            .Property(x => x.Email).HasMaxLength(320);
        modelBuilder.Entity<Newsletter>()
            .Property(x => x.Title).HasMaxLength(200);
        modelBuilder.Entity<Newsletter>()
            .Property(x => x.Subject).HasMaxLength(250);
        modelBuilder.Entity<DeliveryRecord>()
            .HasIndex(x => new { x.NewsletterId, x.SubscriberId }).IsUnique();
    }
}
