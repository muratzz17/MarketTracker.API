using System.Security.Claims;
using System.Text;
using MarketTracker.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MarketTracker.Infrastructure.Auth;

// JwtTokenService = JWT (JSON Web Token) üretir.
//
// ─── JWT nedir? ───
// Giriş yapan kullanıcıya verilen, İMZALI bir "kimlik kartı". Üç parçadan oluşur: başlık.içerik.imza
//   içerik (payload) → { "sub": "42", "email": "murat@...", "exp": 1767225600 ... }
//   imza            → içerik + gizli anahtar ile hesaplanır
// İstemci her istekte bu token'ı gönderir. API imzayı kendi gizli anahtarıyla kontrol eder:
// içerik değiştirilmişse imza tutmaz → istek reddedilir. Böylece veritabanına sormadan kullanıcıyı tanır.
public class JwtTokenService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions _options = options.Value;

    public (string Token, DateTime ExpiresAt) CreateToken(AppUser user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiresMinutes);

        // Claim = token'ın içine yazılan bilgi parçası.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),         // "subject" = kullanıcı Id
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),  // token'ın benzersiz kimliği
        };

        // İmza anahtarı: gizli Key → bayt dizisi. HmacSha256 = imza algoritması.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expiresAt);
    }
}
