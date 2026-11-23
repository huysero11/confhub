using ConfHub.Domain.Accounts;
using ConfHub.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class SessionSpeakerConfiguration : IEntityTypeConfiguration<SessionSpeaker>
{
    public void Configure(EntityTypeBuilder<SessionSpeaker> builder)
    {
        builder.ToTable("SessionSpeakers");
        builder.Ignore(speaker => speaker.DomainEvents);
        builder.Property(speaker => speaker.InvitationStatus).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(speaker => new { speaker.SessionId, speaker.SpeakerId }).IsUnique();
        builder.HasIndex(speaker => speaker.SpeakerId);
        builder.HasOne<User>().WithMany().HasForeignKey(speaker => speaker.SpeakerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
