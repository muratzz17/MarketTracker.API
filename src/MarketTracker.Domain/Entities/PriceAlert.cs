using MarketTracker.Domain.Enums;

namespace MarketTracker.Domain.Entities;

// PriceAlert = kullanıcının fiyat alarmı: "THYAO 320 ₺'yi geçince haber ver".
//
// Tablo: PriceAlerts
public class PriceAlert : BaseEntity
{
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public string Symbol { get; set; } = "";
    public decimal TargetPrice { get; set; }
    public AlertDirection Direction { get; set; }

    // Çalınca false olur (alarm bir kez çalar).
    public bool IsActive { get; set; } = true;
    public DateTime? TriggeredAt { get; set; }
}
