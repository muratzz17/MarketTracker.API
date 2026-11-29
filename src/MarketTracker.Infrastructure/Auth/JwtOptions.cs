namespace MarketTracker.Infrastructure.Auth;

// JwtOptions = appsettings.json'daki "Jwt" bölümünün C# karşılığı (Options Pattern).
//
//   "Jwt": {
//     "Issuer": "MarketTracker.API",       → token'ı KİM üretti
//     "Audience": "MarketTracker.Clients", → token KİMİN için (bizim istemciler)
//     "Key": "....en az 32 karakter....",  → İMZA anahtarı (gizli! GitHub'a gerçeği konmaz)
//     "ExpiresMinutes": 10080              → geçerlilik süresi (10080 dk = 7 gün)
//   }
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "MarketTracker.API";
    public string Audience { get; set; } = "MarketTracker.Clients";
    public string Key { get; set; } = "";
    public int ExpiresMinutes { get; set; } = 60 * 24 * 7;
}
