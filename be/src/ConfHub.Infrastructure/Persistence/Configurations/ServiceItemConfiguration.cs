using ConfHub.Domain.Conferences;
using ConfHub.Domain.ServiceItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfHub.Infrastructure.Persistence.Configurations;

public sealed class ServiceItemConfiguration : IEntityTypeConfiguration<ServiceItem>
{
    public void Configure(EntityTypeBuilder<ServiceItem> builder)
    {
        builder.ToTable("ServiceItems");
        builder.Ignore(serviceItem => serviceItem.DomainEvents);
        builder.Property(serviceItem => serviceItem.NameVi).HasMaxLength(ServiceItem.MaxNameLength).IsRequired();
        builder.Property(serviceItem => serviceItem.NameEn).HasMaxLength(ServiceItem.MaxNameLength).IsRequired();
        builder.Property(serviceItem => serviceItem.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(serviceItem => serviceItem.UnitPrice).HasPrecision(12, 0);

        builder.HasIndex(serviceItem => new { serviceItem.ConferenceId, serviceItem.NameVi }).IsUnique();
        builder.HasOne<Conference>().WithMany().HasForeignKey(serviceItem => serviceItem.ConferenceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(serviceItem => serviceItem.Supplier).WithMany().HasForeignKey(serviceItem => serviceItem.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
