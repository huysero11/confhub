using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<Voucher> builder)
    {
        builder.ToTable("Vouchers");
        builder.Ignore(voucher => voucher.DomainEvents);
        builder.Property(voucher => voucher.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(voucher => voucher.Code).IsUnique();

        // BR96: mỗi (đăng ký, khung nghỉ) tối đa một; cũng chặn hai consumer cấp trùng cùng lúc.
        builder.HasIndex(voucher => new { voucher.RegistrationId, voucher.BreakSlotId }).IsUnique();
        builder.HasIndex(voucher => voucher.BreakSlotId);

        // BR94: xóa khung nghỉ / ngày thì CSDL xóa luôn voucher của khung đó.
        // (Đường còn lại từ Registrations là NoAction — xem RegistrationConfiguration.)
        builder.HasOne<BreakSlot>().WithMany().HasForeignKey(voucher => voucher.BreakSlotId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
