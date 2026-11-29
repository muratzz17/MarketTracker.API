using MarketTracker.Application.Common;
using MarketTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.API.Controllers;

// HealthController = "API ve veritabanı ayakta mı?" kontrolü.
//   GET /api/health
//
// Sunucuya yayınladığımızda (7. adım) izleme araçları bu adrese bakıp API'nin sağlıklı olup olmadığını anlar.
//
// Not: Burada doğrudan AppDbContext kullanıyoruz (Infrastructure sınıfı). Normalde controller'lar
// sadece Application arayüzleriyle konuşur; ama sağlık kontrolü altyapının KENDİSİNİ test ettiği için
// bu küçük istisna kabul edilebilir.
[ApiController]
[Route("api/[controller]")]
public class HealthController(AppDbContext db) : ControllerBase
{
    public record HealthDto(string Api, string Database, IReadOnlyList<string> PendingMigrations);

    [HttpGet]
    public async Task<ActionResult<ApiResponse<HealthDto>>> Get(CancellationToken cancellationToken)
    {
        // CanConnectAsync: veritabanına bağlanabiliyor muyuz? (Hata fırlatmaz, true/false döner.)
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);

        // Henüz veritabanına uygulanmamış migration'lar var mı? ("dotnet ef database update" unutulduysa görünür)
        var pending = canConnect
            ? (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList()
            : new List<string>();

        var health = new HealthDto(
            Api: "çalışıyor",
            Database: canConnect ? "bağlı" : "BAĞLANAMADI",
            PendingMigrations: pending);

        var message = !canConnect
            ? "Veritabanına bağlanılamadı. Postgres.app açık mı?"
            : pending.Count > 0
                ? "Uygulanmamış migration var: dotnet ef database update çalıştır."
                : null;

        return Ok(ApiResponse<HealthDto>.Ok(health, message));
    }
}
