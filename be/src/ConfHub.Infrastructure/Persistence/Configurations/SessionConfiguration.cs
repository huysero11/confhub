using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Sessions");
        builder.Ignore(session => session.DomainEvents);
        builder.Ignore(session => session.HasAcceptedSpeaker);
        builder.Property(session => session.TitleVi).HasMaxLength(200).IsRequired();
        builder.Property(session => session.TitleEn).HasMaxLength(200).IsRequired();
        builder.Property(session => session.AbstractVi).HasMaxLength(4000);
        builder.Property(session => session.AbstractEn).HasMaxLength(4000);
        builder.HasIndex(session => session.ConferenceId);
        builder.HasIndex(session => session.TrackId);
        builder.HasOne<Conference>().WithMany().HasForeignKey(session => session.ConferenceId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: SQL Server không cho 2 đường xóa theo cùng tới Sessions (Conferences → Sessions và
        // Conferences → Tracks → Sessions). Xóa track đang có phiên do handler chặn (TrackInUse).
        builder.HasOne<Track>().WithMany().HasForeignKey(session => session.TrackId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(session => session.SessionSpeakers).WithOne().HasForeignKey(sessionSpeaker => sessionSpeaker.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(session => session.SessionSpeakers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
