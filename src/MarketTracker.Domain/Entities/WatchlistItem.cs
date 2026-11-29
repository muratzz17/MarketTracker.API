namespace MarketTracker.Domain.Entities;

// WatchlistItem = kullanıcının izleme listesindeki bir sembol (+ isteğe bağlı portföy bilgisi).
// Mac uygulamasındaki SQLite tablosunun sunucu tarafındaki karşılığı; farkı: her kayıt bir KULLANICIYA ait.
//
// Tablo: WatchlistItems
public class WatchlistItem : BaseEntity
{
    // ── Hangi kullanıcıya ait? ──
    public int UserId { get; set; }          // yabancı anahtar (foreign key) → Users.Id
    public AppUser User { get; set; } = null!; // navigation property (EF Core doldurur)

    public string Symbol { get; set; } = ""; // "BTC-USD", "THYAO.IS", "GRAM-ALTIN"...
    public int SortOrder { get; set; }        // listedeki sıra
    public bool IsFavorite { get; set; }

    // ── Portföy (isteğe bağlı) ──
    public decimal? Quantity { get; set; }    // elindeki miktar (0,5 BTC, 100 THYAO)
    public decimal? AverageCost { get; set; } // ortalama alış fiyatı
}
