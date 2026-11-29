using MarketTracker.Infrastructure.Prices;

namespace MarketTracker.Tests;

// ─── Unit test nedir? ───
// Kodumuzun küçük bir parçasını (bir metodu) tek başına çalıştırıp
// "bu girdiyle şu sonucu vermeli" diye OTOMATİK kontrol eden kod.
// Kodda bir şeyi değiştirince "dotnet test" yazarsın; bir şeyi bozduysan test kırmızı yanar.
//
// Kalıp (AAA):  Arrange (hazırla) → Act (çalıştır) → Assert (kontrol et)
//
// [Fact]   = tek bir test
// [Theory] + [InlineData(...)] = aynı testi farklı girdilerle birden çok kez çalıştır
public class PriceMathTests
{
    [Fact]
    public void GramFromOunce_BirOnsFiyati31Virgul1035VeKur1_Ise_GramFiyati1Olmali()
    {
        // 1 ons = 31,1035 gram. Ons 31,1035 $ ve kur 1 ise → gram 1 olmalı.
        var gram = PriceMath.GramFromOunce(31.1035m, 1m);

        Assert.Equal(1m, gram);
    }

    [Fact]
    public void GramFromOunce_KurlaCarpilmali()
    {
        // Arrange: ons 311,035 $ (= 10 $/gram), dolar 40 ₺
        // Act
        var gram = PriceMath.GramFromOunce(311.035m, 40m);

        // Assert: 10 $/gram × 40 = 400 ₺/gram
        Assert.Equal(400m, gram);
    }

    [Theory]
    [InlineData(59983.456789, 59983.46)]       // 100 ve üstü → 2 basamak
    [InlineData(1.23456789, 1.2346)]           // 1–100 → 4 basamak
    [InlineData(0.000085423642, 0.00008542)]   // 1'den küçük → 8 basamak
    public void Round_BuyuklugeGoreBasamakSecmeli(double input, double expected)
    {
        // (InlineData decimal kabul etmiyor; double verip decimal'e çeviriyoruz.)
        var result = PriceMath.Round((decimal)input);

        Assert.Equal((decimal)expected, result);
    }

    [Fact]
    public void ChangePercent_100den102ye_Yuzde2Olmali()
    {
        Assert.Equal(2m, PriceMath.ChangePercent(102m, 100m));
    }

    [Fact]
    public void ChangePercent_DususteEksiOlmali()
    {
        Assert.Equal(-5m, PriceMath.ChangePercent(95m, 100m));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    public void ChangePercent_OncekiKapanisYoksaVeya0Ise_NullOlmali(double? previousClose)
    {
        // Sıfıra bölme hatası olmamalı; hesaplanamıyorsa null dönmeli.
        var result = PriceMath.ChangePercent(100m, (decimal?)previousClose);

        Assert.Null(result);
    }
}
