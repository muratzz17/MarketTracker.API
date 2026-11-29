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

    // ── İŞ KURALI (domain logic) ──
    // "Bu fiyat alarmı tetikler mi?" sorusunun cevabı entity'nin KENDİSİNDE.
    // Onion mimarisinde iş kuralları en içteki Domain katmanında yaşar; böylece
    // arka plan servisi de, testler de aynı kuralı kullanır.
    //   Above: fiyat hedefe ulaştı ya da geçti mi?  (>=)
    //   Below: fiyat hedefe indi ya da altına düştü mü? (<=)
    public bool IsTriggeredBy(decimal price) =>
        IsActive && (Direction == AlertDirection.Above ? price >= TargetPrice : price <= TargetPrice);

    // Alarmı "çaldı" olarak işaretle.
    public void MarkTriggered(DateTime now)
    {
        IsActive = false;
        TriggeredAt = now;
    }
}
