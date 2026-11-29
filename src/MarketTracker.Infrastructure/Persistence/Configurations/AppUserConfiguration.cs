using MarketTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketTracker.Infrastructure.Persistence.Configurations;

// IEntityTypeConfiguration<T> = bir tablonun kurallarını (Fluent API) ayrı bir sınıfta tanımlama yolu.
// AppDbContext.OnModelCreating'deki ApplyConfigurationsFromAssembly bunu otomatik bulur.
public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("Users");

        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique(); // aynı e-postayla iki kullanıcı olamaz

        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.DisplayName).HasMaxLength(100);

        // İlişkiler: bir kullanıcı silinirse ona ait izleme listesi ve alarmlar da silinsin (Cascade).
        builder.HasMany(u => u.WatchlistItems)
               .WithOne(w => w.User)
               .HasForeignKey(w => w.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.PriceAlerts)
               .WithOne(a => a.User)
               .HasForeignKey(a => a.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
