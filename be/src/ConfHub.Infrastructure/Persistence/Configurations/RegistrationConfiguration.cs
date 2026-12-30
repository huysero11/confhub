using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> builder)
    {
        builder.ToTable("Registrations");
        builder.Ignore(registration => registration.DomainEvents);
        builder.Ignore(registration => registration.HoldsSeat);

        // Id do Domain sinh trước (Guid v7) để gắn vào dấu quan tâm ngay lúc tạo → EF không tự sinh.
        builder.Property(registration => registration.Id).ValueGeneratedNever();
        builder.Property(registration => registration.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(registration => registration.DietType).HasConversion<string>().HasMaxLength(20);
        builder.Property(registration => registration.TicketCode).HasMaxLength(32);

        builder.HasIndex(registration => new { registration.ConferenceId, registration.UserId }).IsUnique();
        builder.HasIndex(registration => registration.TicketCode).IsUnique().HasFilter("[TicketCode] IS NOT NULL");
        builder.HasIndex(registration => new { registration.TicketTypeId, registration.Status, registration.CreatedAt });

        builder.HasOne<Conference>().WithMany().HasForeignKey(registration => registration.ConferenceId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: Conferences → TicketTypes → Registrations và Conferences → Registrations là 2 đường xóa theo,
        // SQL Server không cho. Loại vé có đăng ký thì handler chặn xóa (TicketTypeInUse).
        builder.HasOne<TicketType>().WithMany().HasForeignKey(registration => registration.TicketTypeId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(registration => registration.User).WithMany().HasForeignKey(registration => registration.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // ClientCascade: CSDL vẫn là NO ACTION (Conferences → Sessions → SessionInterests đã là đường xóa theo),
        // nhưng EF tự xóa dòng bị bỏ khỏi danh sách (sửa quan tâm, từ chối) thay vì báo lỗi "quan hệ bắt buộc bị cắt".
        builder.HasMany(registration => registration.SessionInterests).WithOne()
            .HasForeignKey(sessionInterest => sessionInterest.RegistrationId)
            .OnDelete(DeleteBehavior.ClientCascade);
        builder.Navigation(registration => registration.SessionInterests).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Voucher: cùng lý do ClientCascade (đường xóa theo của CSDL là từ BreakSlots — xem VoucherConfiguration).
        builder.HasMany(registration => registration.Vouchers).WithOne()
            .HasForeignKey(voucher => voucher.RegistrationId)
            .OnDelete(DeleteBehavior.ClientCascade);
        builder.Navigation(registration => registration.Vouchers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
