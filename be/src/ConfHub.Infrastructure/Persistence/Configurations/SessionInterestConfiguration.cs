using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class SessionInterestConfiguration : IEntityTypeConfiguration<SessionInterest>
{
    public void Configure(EntityTypeBuilder<SessionInterest> builder)
    {
        builder.ToTable("SessionInterests");
        builder.Ignore(sessionInterest => sessionInterest.DomainEvents);
        builder.HasIndex(sessionInterest => new { sessionInterest.RegistrationId, sessionInterest.SessionId }).IsUnique();
        builder.HasIndex(sessionInterest => sessionInterest.SessionId);

        // BR61: xóa phiên thì CSDL xóa luôn các dấu quan tâm của phiên đó.
        // (Đường còn lại từ Registrations là NoAction — xem RegistrationConfiguration.)
        builder.HasOne<Session>().WithMany().HasForeignKey(sessionInterest => sessionInterest.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
