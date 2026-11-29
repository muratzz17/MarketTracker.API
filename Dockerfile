# Dockerfile = API'yi "konteyner" olarak paketleme tarifi.
# Konteyner: uygulama + çalışması için gereken her şey tek pakette → her sunucuda aynı şekilde çalışır
# (Linux sunucu, bulut, başka bir bilgisayar...). .NET kurulu olması bile gerekmez.
#
# İKİ AŞAMALI (multi-stage) yapı:
#   1) "build" aşaması: büyük SDK imajında kodu derle/yayınla
#   2) "final" aşaması: sadece çalıştırma ortamı (küçük imaj) + derlenmiş dosyalar
# Böylece son imajda kaynak kod ve SDK yok → küçük ve güvenli.

# ── 1) DERLEME ──
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce sadece proje dosyalarını kopyalayıp restore et.
# Docker her adımı önbelleğe alır: kod değişip paketler değişmezse bu adım tekrar çalışmaz → hızlı build.
COPY global.json Directory.Build.props ./
COPY src/MarketTracker.Domain/MarketTracker.Domain.csproj src/MarketTracker.Domain/
COPY src/MarketTracker.Application/MarketTracker.Application.csproj src/MarketTracker.Application/
COPY src/MarketTracker.Infrastructure/MarketTracker.Infrastructure.csproj src/MarketTracker.Infrastructure/
COPY src/MarketTracker.API/MarketTracker.API.csproj src/MarketTracker.API/
RUN dotnet restore src/MarketTracker.API/MarketTracker.API.csproj

# Şimdi kodun tamamı → yayınla (Release, optimize edilmiş)
COPY src/ src/
RUN dotnet publish src/MarketTracker.API/MarketTracker.API.csproj -c Release -o /app/publish --no-restore

# ── 2) ÇALIŞTIRMA ──
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Konteyner içinde 8080 portunu dinle. "USER app" = root olmayan kullanıcıyla çalış (güvenlik).
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app

ENTRYPOINT ["dotnet", "MarketTracker.API.dll"]
