using MarketTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.Infrastructure.Persistence;

// AppDbContext = veritabanıyla konuştuğumuz köprü (EF Core).
// PostgreSQL'e bağlanma ayarı DependencyInjection.cs'te (UseNpgsql).
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Her DbSet = bir tablo
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();
    public DbSet<PriceAlert> PriceAlerts => Set<PriceAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Tablo ayarlarını (kolon uzunlukları, index'ler, ilişkiler) her entity için AYRI dosyalarda tutuyoruz:
        // Persistence/Configurations/*.cs. Bu satır o klasördeki tüm IEntityTypeConfiguration sınıflarını
        // otomatik bulup uygular. Böylece burası entity sayısı arttıkça şişmez.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // SaveChanges'i araya girerek genişletiyoruz: güncellenen kayıtların UpdatedAt alanını OTOMATİK doldur.
    // Böylece hiçbir yerde "item.UpdatedAt = DateTime.UtcNow" yazmayı unutma riski olmaz.
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // ChangeTracker: EF Core'un "bu istekte hangi nesneler eklendi/değişti" takip listesi.
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = DateTime.UtcNow;
            else if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
