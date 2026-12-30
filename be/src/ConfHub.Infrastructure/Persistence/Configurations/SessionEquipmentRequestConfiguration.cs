using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class SessionEquipmentRequestConfiguration : IEntityTypeConfiguration<SessionEquipmentRequest>
{
    public void Configure(EntityTypeBuilder<SessionEquipmentRequest> builder)
    {
        builder.ToTable("SessionEquipmentRequests");
        builder.Ignore(equipmentRequest => equipmentRequest.DomainEvents);
        builder.Property(equipmentRequest => equipmentRequest.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(equipmentRequest => new { equipmentRequest.SessionId, equipmentRequest.ServiceItemId }).IsUnique();

        builder.HasOne<Session>().WithMany().HasForeignKey(equipmentRequest => equipmentRequest.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: SQL Server không cho 2 đường xóa theo tới cùng bảng (qua Sessions và qua ServiceItems).
        // Mặt hàng đang được yêu cầu thì handler chặn xóa (ServiceItemInUse).
        builder.HasOne<ServiceItem>().WithMany().HasForeignKey(equipmentRequest => equipmentRequest.ServiceItemId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
