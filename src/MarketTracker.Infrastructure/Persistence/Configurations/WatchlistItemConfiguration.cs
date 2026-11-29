using MarketTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketTracker.Infrastructure.Persistence.Configurations;

public class WatchlistItemConfiguration : IEntityTypeConfiguration<WatchlistItem>
{
    public void Configure(EntityTypeBuilder<WatchlistItem> builder)
    {
        builder.ToTable("WatchlistItems");

        builder.Property(w => w.Symbol).HasMaxLength(32).IsRequired();

        // Bir kullanıcı aynı sembolü iki kez ekleyemesin.
        // (Farklı kullanıcılar aynı sembolü ekleyebilir → index UserId + Symbol birlikte.)
        builder.HasIndex(w => new { w.UserId, w.Symbol }).IsUnique();

        // decimal hassasiyeti: toplam 28 basamak, virgülden sonra 10 basamak.
        // (Kripto miktarları 0,00012345 gibi çok küçük olabilir.)
        builder.Property(w => w.Quantity).HasPrecision(28, 10);
        builder.Property(w => w.AverageCost).HasPrecision(28, 10);
    }
}
