# MarketTracker.API

Kripto, döviz, altın, BIST ve global hisse fiyatlarını sunan **ASP.NET Core Web API**.
Mac, Windows, Android ve iPhone istemcilerinin (ör. [MarketTracker.Mac](https://github.com/muratzz17/MarketTracker.Mac)) ortak backend'i.

## Mimari (Onion / Katmanlı)

```
src/
├── MarketTracker.Domain          → Entity'ler (AppUser, WatchlistItem, PriceAlert), iş kuralları
├── MarketTracker.Application     → Arayüzler (IPriceService, IWatchlistService...), DTO'lar, ApiResponse
├── MarketTracker.Infrastructure  → EF Core + PostgreSQL, Yahoo Finance, önbellek, JWT, servisler, arka plan alarm kontrolü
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

## 📌 Cuma yapılacaklar (Mac'te, sırayla)

**1) API'yi çalıştır**

```bash
# Postgres.app açık olsun (menü çubuğunda fil 🐘, "Running")
cd ~/MarketTracker.API
git pull
dotnet run --project src/MarketTracker.API
```

Tarayıcıda **http://localhost:5080/api/health** → `"database": "bağlı"`. Tablolar açılışta otomatik oluşur (migration repoda hazır).

**2) Mac uygulamasını güncelle** (yeni terminal sekmesi: ⌘T)

```bash
cd ~/MarketTracker.Mac
git pull
bash scripts/build-app.sh --install
open /Applications/MarketTracker.app
```

**3) Uygulamayı API'ye bağla**

Menü çubuğu ikonu → **Hesap / Sunucu…** → adres `http://localhost:5080`, e-posta + şifre → **Kayıt ol**.
Uygulama yeniden açılır; mevcut listen, favorilerin, portföyün ve alarmların sunucuya aktarılır.
Yerel moda dönmek için aynı pencerede **Yerel moda dön**.

## Docker ile çalıştırma (sunucuya koymak için)

API + PostgreSQL tek komutla:

```bash
JWT_KEY="en-az-32-karakterlik-gizli-bir-anahtar" DB_PASSWORD="guclu-bir-sifre" docker compose up -d --build
```

→ **http://localhost:8080/api/health**. Canlı ortamda gizli değerler ortam değişkeniyle verilir:

| Ortam değişkeni | Anlamı |
|---|---|
| `ConnectionStrings__Default` | PostgreSQL bağlantı cümlesi |
| `Jwt__Key` | Token imzalama anahtarı (en az 32 karakter) |
| `Database__MigrateOnStartup` | `true` → açılışta tabloları oluştur/güncelle |

CI her push'ta Docker imajını derleyip API + PostgreSQL'i ayağa kaldırır ve kayıt → giriş → izleme listesi akışını uçtan uca dener.

## Endpoint'ler

| Metot | Adres | Açıklama |
|---|---|---|
| GET | `/api/prices?symbols=BTC-USD,THYAO.IS` | Birden çok sembolün fiyatı (en fazla 30) |
| GET | `/api/prices/{symbol}` | Tek sembolün fiyatı |
| GET | `/api/health` | API ve veritabanı durumu |
| POST | `/api/auth/register` | Kayıt → token |
| POST | `/api/auth/login` | Giriş → token |
| GET | `/api/auth/me` 🔒 | Giriş yapan kullanıcı |
| GET | `/api/watchlist?includePrices=true` 🔒 | İzleme listesi (+ fiyatlar) |
| POST | `/api/watchlist` 🔒 | `{ "symbol": "THYAO.IS" }` ekle |
| DELETE | `/api/watchlist/{symbol}` 🔒 | Sil |
| PUT | `/api/watchlist/{symbol}/favorite` 🔒 | `{ "isFavorite": true }` |
| PUT | `/api/watchlist/{symbol}/position` 🔒 | `{ "quantity": 20, "averageCost": 312 }` |
| PUT | `/api/watchlist/order` 🔒 | `{ "symbols": [...] }` sıralama |
| GET | `/api/portfolio` 🔒 | Portföy özeti (TL'ye çevrilmiş toplam, kâr/zarar) |
| GET | `/api/alerts?status=active\|triggered&triggeredSince=...` 🔒 | Alarmlar |
| POST | `/api/alerts` 🔒 | `{ "symbol": "THYAO.IS", "targetPrice": 320 }` (yön otomatik) |
| DELETE | `/api/alerts/{id}` 🔒 | Alarm sil |

🔒 = `Authorization: Bearer <token>` gerekir (Scalar'da sağ üstteki kilit alanına token'ı yapıştır).
Alarmlar sunucuda arka planda 30 sn'de bir kontrol edilir (`AlertCheckerService`).

Sembol örnekleri: `BTC-USD` (kripto) · `USDTRY=X` (döviz) · `GC=F` (ons altın) · `GRAM-ALTIN` (gram altın, ₺) · `THYAO.IS` (BIST) · `AAPL` (global)

## Yol Haritası

| Adım | İçerik | Durum |
|---|---|---|
| 1 | Onion iskelet, Yahoo fiyat servisi, önbellek (Decorator), ApiResponse, Scalar | ✅ |
| 2 | Global exception middleware, istek loglama, doğrulama, xUnit testleri | ✅ |
| 3 | PostgreSQL + EF Core + Migration | ✅ |
| 4 | JWT ile kayıt / giriş | ✅ |
| 5 | Kullanıcıya özel izleme listesi, portföy, alarm endpoint'leri + arka plan alarm kontrolü | ✅ |
| 6 | MarketTracker.Mac'i API'ye bağlama | ✅ |
| 7 | Docker + docker-compose (yayına hazır) | ✅ |
| 8 | Bulut sunucuya yükleme, Windows / mobil istemciler | ⏳ sonraki |
