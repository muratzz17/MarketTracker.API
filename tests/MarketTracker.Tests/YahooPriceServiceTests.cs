using System.Globalization;
using System.Net;
using System.Text;
using MarketTracker.Infrastructure.Prices;

namespace MarketTracker.Tests;

// YahooPriceService testleri: Yahoo'nun cevabını doğru okuyor mu, gram altını doğru hesaplıyor mu?
//
// Gerçek internete çıkmadan test etmek için HttpClient'a SAHTE bir "HttpMessageHandler" veriyoruz.
// HttpClient her isteği bu handler'a gönderir; biz de önceden hazırladığımız JSON'u döneriz.
public class YahooPriceServiceTests
{
    // Sembol → sahte JSON cevabı. Listede olmayan sembol için 404 döner (Yahoo'daki gibi).
    private sealed class StubHandler(Dictionary<string, string> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Adres: .../v8/finance/chart/GC%3DF?range=... → sembolü çıkar ("GC=F")
            var path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);

            foreach (var (symbol, json) in responses)
            {
                if (path.EndsWith("/" + symbol))
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(json, Encoding.UTF8, "application/json"),
                    });
                }
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    // Yahoo'nun chart cevabının küçük bir taklidi.
    // Sayıları InvariantCulture ile yazıyoruz: Türkçe ayarlı bilgisayarda 309.75 → "309,75" olur ve JSON bozulur!
    private static string ChartJson(string symbol, decimal priceValue, decimal previousCloseValue, string currency)
    {
        var price = priceValue.ToString(CultureInfo.InvariantCulture);
        var previousClose = previousCloseValue.ToString(CultureInfo.InvariantCulture);
        return $$"""
        {
          "chart": {
            "result": [
              {
                "meta": {
                  "symbol": "{{symbol}}",
                  "regularMarketPrice": {{price}},
                  "chartPreviousClose": {{previousClose}},
                  "currency": "{{currency}}",
                  "longName": "{{symbol}} Test"
                },
                "indicators": { "quote": [ { "close": [{{previousClose}}, {{price}}] } ] }
              }
            ]
          }
        }
        """;
    }

    private static YahooPriceService CreateService(Dictionary<string, string> responses)
    {
        var http = new HttpClient(new StubHandler(responses))
        {
            BaseAddress = new Uri("https://query1.finance.yahoo.com/"),
        };
        return new YahooPriceService(http);
    }

    [Fact]
    public async Task NormalSembol_FiyatVeYuzdeDegisimDogruOkunmali()
    {
        var service = CreateService(new()
        {
            ["THYAO.IS"] = ChartJson("THYAO.IS", 314m, 309.75m, "TRY"),
        });

        var quote = Assert.Single(await service.GetPricesAsync(["THYAO.IS"]));

        Assert.Equal(314m, quote.Price);
        Assert.Equal("TRY", quote.Currency);
        Assert.Equal(1.37m, quote.ChangePercent); // (314 − 309,75) / 309,75 × 100 ≈ 1,37
        Assert.Equal(2, quote.History.Count);
    }

    [Fact]
    public async Task GramAltin_OnsVeDolarKurundanHesaplanmali()
    {
        var service = CreateService(new()
        {
            ["GC=F"] = ChartJson("GC=F", 3110.35m, 3110.35m, "USD"),     // ons 3110,35 $ = 100 $/gram
            ["USDTRY=X"] = ChartJson("USDTRY=X", 40m, 40m, "TRY"),
        });

        var quote = Assert.Single(await service.GetPricesAsync(["GRAM-ALTIN"]));

        Assert.Equal(4000m, quote.Price);      // 100 $/gram × 40 ₺ = 4000 ₺
        Assert.Equal("TRY", quote.Currency);
        Assert.Equal("Gram Altın", quote.Name);
    }

    [Fact]
    public async Task OlmayanSembol_HataVermedenAtlanmali()
    {
        var service = CreateService(new()
        {
            ["AAPL"] = ChartJson("AAPL", 230m, 228m, "USD"),
        });

        // YOKBOYLE için sahte sunucu 404 döner → o sembol atlanmalı, AAPL yine gelmeli.
        var quotes = await service.GetPricesAsync(["AAPL", "YOKBOYLE"]);

        var quote = Assert.Single(quotes);
        Assert.Equal("AAPL", quote.Symbol);
    }
}
