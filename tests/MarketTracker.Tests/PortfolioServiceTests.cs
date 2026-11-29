using MarketTracker.Infrastructure.Portfolio;
using MarketTracker.Infrastructure.Watchlist;

namespace MarketTracker.Tests;

public class PortfolioServiceTests
{
    [Fact]
    public async Task Ozet_FarkliParaBirimleriKurlaTLyeCevrilipToplanmali()
    {
        var prices = new StaticPriceService(new()
        {
            ["THYAO.IS"] = (314m, "TRY"),
            ["AAPL"] = (200m, "USD"),
            ["USDTRY=X"] = (40m, "TRY"),
        });
        var db = TestDb.Create();
        var user = new FakeCurrentUser();
        var watchlist = new WatchlistService(db, user, prices);

        await watchlist.AddAsync("THYAO.IS");
        await watchlist.AddAsync("AAPL");
        await watchlist.SetPositionAsync("THYAO.IS", 20, 312); // 20 × 314 = 6280 ₺, maliyet 6240 ₺
        await watchlist.SetPositionAsync("AAPL", 2, 150);       // 2 × 200 = 400 $ = 16000 ₺, maliyet 300 $ = 12000 ₺

        var summary = await new PortfolioService(db, user, prices).GetSummaryAsync();

        Assert.Equal(2, summary.Positions.Count);
        Assert.Equal(22280m, summary.TotalValueTry);   // 6280 + 16000
        Assert.Equal(18240m, summary.TotalCostTry);    // 6240 + 12000
        Assert.Equal(4040m, summary.ProfitTry);        // 22280 − 18240

        var aapl = summary.Positions.Single(p => p.Symbol == "AAPL");
        Assert.Equal(400m, aapl.Value);
        Assert.Equal(16000m, aapl.ValueTry);
        Assert.Equal(100m, aapl.Profit);               // 400 − 300 $
        Assert.Equal(33.33m, aapl.ProfitPercent);
    }

    [Fact]
    public async Task PortfoyBossa_SifirDonmeli()
    {
        var summary = await new PortfolioService(TestDb.Create(), new FakeCurrentUser(), new StaticPriceService(new()))
            .GetSummaryAsync();

        Assert.Equal(0m, summary.TotalValueTry);
        Assert.Empty(summary.Positions);
    }
}
