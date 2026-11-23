using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Speakers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class SpeakerAvailabilityConfiguration : IEntityTypeConfiguration<SpeakerAvailability>
{
    public void Configure(EntityTypeBuilder<SpeakerAvailability> builder)
    {
        builder.ToTable("SpeakerAvailabilities");
        builder.Ignore(availability => availability.DomainEvents);
        builder.ComplexProperty(availability => availability.Time, time =>
        {
            time.Property(range => range.Start).HasColumnName("StartTime").HasColumnType("time(0)");
            time.Property(range => range.End).HasColumnName("EndTime").HasColumnType("time(0)");
            time.Ignore(range => range.DurationMinutes);
        });
        builder.HasIndex(availability => new { availability.SpeakerId, availability.ConferenceDayId });

        // BR25: xóa ngày xóa theo giờ rảnh của ngày đó.
        builder.HasOne<ConferenceDay>().WithMany().HasForeignKey(availability => availability.ConferenceDayId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(availability => availability.SpeakerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
