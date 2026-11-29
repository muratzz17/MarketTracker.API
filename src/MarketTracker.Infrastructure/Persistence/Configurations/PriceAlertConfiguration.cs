using MarketTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketTracker.Infrastructure.Persistence.Configurations;

public class PriceAlertConfiguration : IEntityTypeConfiguration<PriceAlert>
{
    public void Configure(EntityTypeBuilder<PriceAlert> builder)
    {
        builder.ToTable("PriceAlerts");

        builder.Property(a => a.Symbol).HasMaxLength(32).IsRequired();
        builder.Property(a => a.TargetPrice).HasPrecision(28, 10);

        // Arka plan alarm kontrolü "aktif alarmları getir" sorgusunu çok sık çalıştıracak → index.
        builder.HasIndex(a => new { a.IsActive, a.Symbol });
    }
}
