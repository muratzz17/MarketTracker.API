namespace MarketTracker.Domain.Enums;

// Alarm yönü: fiyat hedefin ÜSTÜNE mi çıkınca, ALTINA mı düşünce?
// Veritabanında sayı olarak saklanır (Above = 0, Below = 1).
public enum AlertDirection
{
    Above = 0,
    Below = 1,
}
