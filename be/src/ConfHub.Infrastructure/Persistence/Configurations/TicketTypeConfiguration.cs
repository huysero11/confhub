using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> builder)
    {
        builder.ToTable("TicketTypes");
        builder.Ignore(ticketType => ticketType.DomainEvents);
        builder.Ignore(ticketType => ticketType.Remaining);
        builder.Property(ticketType => ticketType.NameVi).HasMaxLength(TicketType.MaxNameLength).IsRequired();
        builder.Property(ticketType => ticketType.NameEn).HasMaxLength(TicketType.MaxNameLength).IsRequired();
        builder.Property(ticketType => ticketType.Price).HasPrecision(12, 0);

        // Concurrency token: UPDATE kèm điều kiện "HeldCount = giá trị lúc đọc"; yêu cầu khác đổi trước
        // thì 0 dòng được cập nhật → EF ném DbUpdateConcurrencyException (BR52, dùng ở T4.4).
        builder.Property(ticketType => ticketType.HeldCount).IsConcurrencyToken();

        builder.HasIndex(ticketType => new { ticketType.ConferenceId, ticketType.NameVi }).IsUnique();
        builder.HasOne<Conference>().WithMany().HasForeignKey(ticketType => ticketType.ConferenceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
