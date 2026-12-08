using AgendaNexus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaNexus.Infrastructure.Persistence.Configurations;

public sealed class ContactAuditLogConfiguration : IEntityTypeConfiguration<ContactAuditLog>
{
    public void Configure(EntityTypeBuilder<ContactAuditLog> builder)
    {
        builder.ToTable("contact_audit_logs");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(a => a.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(a => a.ContactId)
            .HasColumnName("contact_id")
            .IsRequired();

        builder.Property(a => a.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(a => a.ContactName)
            .HasColumnName("contact_name")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(a => a.ContactEmail)
            .HasColumnName("contact_email")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(a => a.ContactPhone)
            .HasColumnName("contact_phone")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(a => a.ProcessedAt)
            .HasColumnName("processed_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .HasConstraintName("fk_contact_audit_logs_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.UserId, a.OccurredAt })
            .HasDatabaseName("ix_contact_audit_logs_user_occurred_at");

        builder.HasIndex(a => a.ContactId)
            .HasDatabaseName("ix_contact_audit_logs_contact_id");
    }
}
