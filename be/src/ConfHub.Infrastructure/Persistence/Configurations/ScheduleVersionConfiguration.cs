using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class ScheduleVersionConfiguration : IEntityTypeConfiguration<ScheduleVersion>
{
    public void Configure(EntityTypeBuilder<ScheduleVersion> builder)
    {
        builder.ToTable("ScheduleVersions");
        builder.Ignore(version => version.DomainEvents);
        builder.Ignore(version => version.Weights);

        // Id do Domain sinh (Guid v7) để đưa vào hàng đợi ngay sau khi lưu → EF không tự sinh.
        builder.Property(version => version.Id).ValueGeneratedNever();
        builder.Property(version => version.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(version => version.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(version => version.ConflictWeight).HasColumnName("W1");
        builder.Property(version => version.LoadWeight).HasColumnName("W2");
        builder.Property(version => version.WasteWeight).HasColumnName("W3");
        builder.Property(version => version.PublishedAt)
            .HasColumnType("datetime2")
            .HasConversion(
                utc => utc,
                stored => stored.HasValue ? DateTime.SpecifyKind(stored.Value, DateTimeKind.Utc) : (DateTime?)null);

        builder.HasIndex(version => new { version.ConferenceId, version.Number }).IsUnique();

        // Mỗi hội nghị tối đa 1 bản đang công bố và 1 bản đang chạy — CSDL chặn cả khi hai request đến cùng lúc.
        builder.HasIndex(version => version.ConferenceId, "IX_ScheduleVersions_OnePublished")
            .IsUnique()
            .HasFilter("[Status] = N'Published'");
        builder.HasIndex(version => version.ConferenceId, "IX_ScheduleVersions_OneRunning")
            .IsUnique()
            .HasFilter("[Status] = N'Running'");

        // NoAction: Conferences → Sessions → ScheduleItems đã là đường xóa theo, thêm Conferences → ScheduleVersions
        // → ScheduleItems thì SQL Server báo nhiều đường. Hội nghị có bản lịch không còn Draft nên không xóa được (BR24).
        builder.HasOne<Conference>().WithMany().HasForeignKey(version => version.ConferenceId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ScheduleVersion>().WithMany().HasForeignKey(version => version.BaseVersionId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(version => version.Items).WithOne().HasForeignKey(item => item.VersionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(version => version.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
