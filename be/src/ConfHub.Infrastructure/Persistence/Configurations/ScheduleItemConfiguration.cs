using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class ScheduleItemConfiguration : IEntityTypeConfiguration<ScheduleItem>
{
    public void Configure(EntityTypeBuilder<ScheduleItem> builder)
    {
        builder.ToTable("ScheduleItems");
        builder.Ignore(item => item.DomainEvents);
        builder.Ignore(item => item.IsPlaced);

        // Id do Domain sinh (Guid v7) khi thêm vào bản đã lưu → EF phải INSERT, không UPDATE.
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.StartTime).HasColumnType("time(0)");
        builder.Property(item => item.UnplacedReason).HasMaxLength(200);
        builder.HasIndex(item => new { item.VersionId, item.SessionId }).IsUnique();

        // BR78: xóa phiên thì CSDL xóa vị trí của phiên ở mọi bản.
        builder.HasOne<Session>().WithMany().HasForeignKey(item => item.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: handler chuyển vị trí về chưa xếp trước khi xóa phòng / ngày (BR78) — và tránh đường xóa theo thứ hai
        // từ Conferences.
        builder.HasOne<ConferenceDay>().WithMany().HasForeignKey(item => item.ConferenceDayId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Room>().WithMany().HasForeignKey(item => item.RoomId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
