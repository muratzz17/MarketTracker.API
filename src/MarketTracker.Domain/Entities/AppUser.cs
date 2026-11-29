namespace MarketTracker.Domain.Entities;

// AppUser = uygulama kullanıcısı. (Kayıt/giriş ve JWT işlemleri 4. adımda gelecek;
// tabloyu şimdiden oluşturuyoruz ki izleme listesi ve alarmlar bir kullanıcıya bağlanabilsin.)
//
// Tablo: Users
public class AppUser : BaseEntity
{
    public string Email { get; set; } = "";

    // Şifrenin KENDİSİ asla saklanmaz; sadece "hash"i (geri döndürülemez şifrelenmiş hali).
    public string PasswordHash { get; set; } = "";

    public string? DisplayName { get; set; }

    // ── İlişkiler (navigation properties) ──
    // Bir kullanıcının birden çok izleme listesi kaydı ve alarmı olur (one-to-many / bire-çok).
    // EF Core bunlara bakıp yabancı anahtarları (foreign key) anlar.
    public ICollection<WatchlistItem> WatchlistItems { get; set; } = new List<WatchlistItem>();
    public ICollection<PriceAlert> PriceAlerts { get; set; } = new List<PriceAlert>();
}
