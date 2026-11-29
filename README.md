# MarketTracker.API

Kripto, döviz, altın, BIST ve global hisse fiyatlarını sunan **ASP.NET Core Web API**.
Mac, Windows, Android ve iPhone istemcilerinin (ör. [MarketTracker.Mac](https://github.com/muratzz17/MarketTracker.Mac)) ortak backend'i.

## Mimari (Onion / Katmanlı)

```
src/
├── MarketTracker.Domain          → Entity'ler, iş kuralları (hiçbir şeye bağımlı değil)
├── MarketTracker.Application     → Arayüzler (IPriceService), DTO'lar, ApiResponse
├── MarketTracker.Infrastructure  → Yahoo Finance, önbellek, (ileride) EF Core + PostgreSQL, JWT
└── MarketTracker.API             → Controller'lar, Program.cs, middleware
tests/
└── MarketTracker.Tests           → xUnit testleri
```

Bağımlılık yönü içe doğru: `API → Infrastructure → Application → Domain`

## Çalıştırma

```bash
dotnet run --project src/MarketTracker.API
```

Tarayıcıda **http://localhost:5080/scalar** → API test ekranı.

Testleri çalıştırmak:

```bash
dotnet test
```

## Hata cevapları

Bütün hatalar da aynı kalıpta döner (`ExceptionHandlingMiddleware`):

```json
{ "success": false, "data": null, "message": "XYZ için fiyat bulunamadı.", "errors": null }
```

## Endpoint'ler

| Metot | Adres | Açıklama |
|---|---|---|
| GET | `/api/prices?symbols=BTC-USD,THYAO.IS` | Birden çok sembolün fiyatı |
| GET | `/api/prices/{symbol}` | Tek sembolün fiyatı |

Sembol örnekleri: `BTC-USD` (kripto) · `USDTRY=X` (döviz) · `GC=F` (ons altın) · `GRAM-ALTIN` (gram altın, ₺) · `THYAO.IS` (BIST) · `AAPL` (global)

## Yol Haritası

| Adım | İçerik | Durum |
|---|---|---|
| 1 | Onion iskelet, Yahoo fiyat servisi, önbellek (Decorator), ApiResponse, Scalar | ✅ |
| 2 | Global exception middleware, istek loglama, doğrulama, xUnit testleri | ✅ |
| 3 | PostgreSQL + EF Core + Migration | ⏳ |
| 4 | JWT ile kayıt / giriş | ⏳ |
| 5 | Kullanıcıya özel izleme listesi, portföy, alarm endpoint'leri | ⏳ |
| 6 | MarketTracker.Mac'i API'ye bağlama | ⏳ |
| 7 | Yayına alma (bulut) | ⏳ |
