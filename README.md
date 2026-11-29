# MarketTracker.API

Kripto, döviz, altın, BIST ve global hisse fiyatlarını sunan **ASP.NET Core Web API**.
Mac, Windows, Android ve iPhone istemcilerinin (ör. [MarketTracker.Mac](https://github.com/muratzz17/MarketTracker.Mac)) ortak backend'i.

## Mimari (Onion / Katmanlı)

```
src/
├── MarketTracker.Domain          → Entity'ler (AppUser, WatchlistItem, PriceAlert), iş kuralları
├── MarketTracker.Application     → Arayüzler (IPriceService), DTO'lar, ApiResponse
├── MarketTracker.Infrastructure  → EF Core + PostgreSQL (AppDbContext), Yahoo Finance, önbellek, (ileride) JWT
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

## 📌 Cuma yapılacaklar (3. adımı bitirmek)

Mac'te, VS Code terminalinde sırayla:

```bash
# 0) Postgres.app açık olsun (menü çubuğunda fil 🐘, yeşil "Running")

# 1) Kodu çek
cd ~/MarketTracker.API
git pull

# 2) EF Core komut aracını kur (bilgisayara BİR KERE)
dotnet tool install --global dotnet-ef
export PATH="$PATH:$HOME/.dotnet/tools"

# 3) İlk migration'ı üret (Entity'lere bakıp tabloları oluşturan C# kodu yazar)
dotnet ef migrations add InitialCreate \
  --project src/MarketTracker.Infrastructure \
  --startup-project src/MarketTracker.API \
  --output-dir Persistence/Migrations

# 4) API'yi çalıştır → migration otomatik uygulanır, "markettracker" veritabanı ve tablolar oluşur
dotnet run --project src/MarketTracker.API
```

5) Tarayıcıda **http://localhost:5080/api/health** → `"database": "bağlı"` görmelisin.

6) Üretilen migration dosyalarını GitHub'a gönder:

```bash
git add -A
git commit -m "InitialCreate migration"
git push
```

## Endpoint'ler

| Metot | Adres | Açıklama |
|---|---|---|
| GET | `/api/prices?symbols=BTC-USD,THYAO.IS` | Birden çok sembolün fiyatı |
| GET | `/api/prices/{symbol}` | Tek sembolün fiyatı |
| GET | `/api/health` | API ve veritabanı durumu |

Sembol örnekleri: `BTC-USD` (kripto) · `USDTRY=X` (döviz) · `GC=F` (ons altın) · `GRAM-ALTIN` (gram altın, ₺) · `THYAO.IS` (BIST) · `AAPL` (global)

## Yol Haritası

| Adım | İçerik | Durum |
|---|---|---|
| 1 | Onion iskelet, Yahoo fiyat servisi, önbellek (Decorator), ApiResponse, Scalar | ✅ |
| 2 | Global exception middleware, istek loglama, doğrulama, xUnit testleri | ✅ |
| 3 | PostgreSQL + EF Core + Migration | 🔄 kod hazır, migration Mac'te üretilecek |
| 4 | JWT ile kayıt / giriş | ⏳ |
| 5 | Kullanıcıya özel izleme listesi, portföy, alarm endpoint'leri | ⏳ |
| 6 | MarketTracker.Mac'i API'ye bağlama | ⏳ |
| 7 | Yayına alma (bulut) | ⏳ |
