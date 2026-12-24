
using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Data;

public sealed class NewsletterDbContext(
    DbContextOptions<NewsletterDbContext> options)
    : DbContext(options)
{
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<Newsletter> Newsletters => Set<Newsletter>();
    public DbSet<DeliveryRecord> DeliveryRecords => Set<DeliveryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Subscriber configuration
        modelBuilder.Entity<Subscriber>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(320);

            entity.HasIndex(x => x.Email)
                .IsUnique();
        });

        // Newsletter configuration
        modelBuilder.Entity<Newsletter>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Subject)
                .IsRequired()
                .HasMaxLength(250);

            entity.Property(x => x.HtmlContent)
                .IsRequired()
                .HasColumnType("nvarchar(max)");

            entity.Property(x => x.Status)
                .IsRequired();

            entity.Property(x => x.CreatedUtc)
                .IsRequired();

            entity.Property(x => x.PublishedUtc)
                .IsRequired(false);
        });

        // Delivery record configuration
        modelBuilder.Entity<DeliveryRecord>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.NewsletterId,
                x.SubscriberId
            }).IsUnique();

            entity.HasOne<Newsletter>()
                .WithMany()
                .HasForeignKey(x => x.NewsletterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Subscriber>()
                .WithMany()
                .HasForeignKey(x => x.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
