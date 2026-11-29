using MarketTracker.Application.Auth;
using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Domain.Entities;
using MarketTracker.Infrastructure.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace MarketTracker.Tests;

// AuthService testleri: kayıt, giriş, doğrulama kuralları ve JWT içeriği.
public class AuthServiceTests
{
    private const string TestKey = "test-anahtari-en-az-otuz-iki-karakter-uzunlugunda-olmali";

    private static (AuthService service, Infrastructure.Persistence.AppDbContext db) CreateService()
    {
        var db = TestDb.Create();
        var tokenService = new JwtTokenService(Options.Create(new JwtOptions { Key = TestKey }));
        return (new AuthService(db, tokenService, new PasswordHasher<AppUser>()), db);
    }

    [Fact]
    public async Task Register_BasariliysaTokenVeKullaniciDonmeli()
    {
        var (service, _) = CreateService();

        var result = await service.RegisterAsync(new RegisterRequest("murat@test.com", "gizli123", "Murat"));

        Assert.False(string.IsNullOrEmpty(result.Token));
        Assert.Equal("murat@test.com", result.User.Email);
        Assert.Equal("Murat", result.User.DisplayName);
    }

    [Fact]
    public async Task Register_SifreVeritabaninaDuzMetinOlarakYazilmamali()
    {
        var (service, db) = CreateService();

        await service.RegisterAsync(new RegisterRequest("murat@test.com", "gizli123", null));

        var user = Assert.Single(db.Users);
        Assert.NotEqual("gizli123", user.PasswordHash);
        Assert.DoesNotContain("gizli123", user.PasswordHash);
    }

    [Fact]
    public async Task Register_EpostaKucukHarfeCevrilmeli_AyniEpostaIkinciKezKaydedilememeli()
    {
        var (service, _) = CreateService();
        await service.RegisterAsync(new RegisterRequest("  Murat@Test.COM ", "gizli123", null));

        // Büyük/küçük harf farkıyla ikinci hesap açılamamalı → 409
        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RegisterAsync(new RegisterRequest("murat@test.com", "baskasifre", null)));
    }

    [Theory]
    [InlineData("gecersiz-eposta", "gizli123")]  // e-posta formatı yanlış
    [InlineData("murat@test.com", "123")]        // şifre çok kısa
    [InlineData("", "")]                         // ikisi de boş
    public async Task Register_GecersizBilgilerdeBadRequestFirlatmali(string email, string password)
    {
        var (service, _) = CreateService();

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.RegisterAsync(new RegisterRequest(email, password, null)));
    }

    [Fact]
    public async Task Login_DogruSifreyleTokenDonmeli()
    {
        var (service, _) = CreateService();
        await service.RegisterAsync(new RegisterRequest("murat@test.com", "gizli123", null));

        var result = await service.LoginAsync(new LoginRequest("MURAT@test.com", "gizli123"));

        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Theory]
    [InlineData("murat@test.com", "yanlisSifre")] // şifre yanlış
    [InlineData("yok@test.com", "gizli123")]      // kullanıcı yok
    public async Task Login_HataliBilgilerdeUnauthorizedFirlatmali(string email, string password)
    {
        var (service, _) = CreateService();
        await service.RegisterAsync(new RegisterRequest("murat@test.com", "gizli123", null));

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest(email, password)));

        // İki durumda da AYNI mesaj (güvenlik: hangi e-postanın kayıtlı olduğu belli olmasın)
        Assert.Equal("E-posta veya şifre hatalı.", ex.Message);
    }

    [Fact]
    public async Task Token_KullaniciIdVeEpostaIcermeli()
    {
        var (service, _) = CreateService();

        var result = await service.RegisterAsync(new RegisterRequest("murat@test.com", "gizli123", null));

        // Token'ı çöz ve içine bak (imza kontrolü yapmadan sadece okuma)
        var token = new JsonWebTokenHandler().ReadJsonWebToken(result.Token);
        Assert.Equal(result.User.Id.ToString(), token.Subject);
        Assert.Equal("murat@test.com", token.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.True(token.ValidTo > DateTime.UtcNow);
    }
}
