namespace MarketTracker.Infrastructure.Prices;

// PriceMath = fiyat hesaplarının toplandığı yer.
// Ayrı ve "static" (nesne oluşturmadan kullanılan) bir sınıf yaptık ki
// unit testlerde doğrudan test edebilelim (tests/MarketTracker.Tests/PriceMathTests.cs).
public static class PriceMath
{
    // 1 troy ons = 31,1035 gram (değerli metallerde kullanılan ölçü)
    public const decimal GramsPerTroyOunce = 31.1035m;

    // Gram fiyatı (TL) = ons fiyatı (USD) × dolar kuru (USD/TRY) ÷ 31,1035
    public static decimal GramFromOunce(decimal ouncePriceUsd, decimal usdTryRate) =>
        ouncePriceUsd * usdTryRate / GramsPerTroyOunce;

    // Fiyatı büyüklüğüne göre anlamlı basamağa yuvarla (JSON şişmesin):
    //   59983.456789  → 59983.46       (100 ve üstü: 2 basamak)
    //   1.23456789    → 1.2346         (1–100 arası: 4 basamak)
    //   0.0000854236  → 0.00008542     (1'den küçük: 8 basamak — küçük coinler için)
    public static decimal Round(decimal value) =>
        Math.Round(value, Math.Abs(value) >= 100 ? 2 : Math.Abs(value) >= 1 ? 4 : 8);

    // Günlük % değişim = (şimdi − önceki) / önceki × 100, 2 basamak.
    // Önceki kapanış yoksa ya da 0 ise hesaplanamaz → null.
    public static decimal? ChangePercent(decimal price, decimal? previousClose) =>
        previousClose is > 0
            ? Math.Round((price - previousClose.Value) / previousClose.Value * 100, 2)
            : null;
}
