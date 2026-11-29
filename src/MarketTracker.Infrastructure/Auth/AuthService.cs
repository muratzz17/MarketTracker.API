using System.Net.Mail;
using MarketTracker.Application.Auth;
using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Domain.Entities;
using MarketTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.Infrastructure.Auth;

// AuthService = kayıt ve giriş işlemlerinin uygulaması.
public class AuthService(AppDbContext db, JwtTokenService tokenService, IPasswordHasher<AppUser> passwordHasher)
    : IAuthService
{
    private const int MinPasswordLength = 6;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        // ── Doğrulama ──
        var errors = new List<string>();
        if (!IsValidEmail(email)) errors.Add("Geçerli bir e-posta adresi gir.");
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < MinPasswordLength)
            errors.Add($"Şifre en az {MinPasswordLength} karakter olmalı.");
        if (errors.Count > 0)
            throw new BadRequestException("Kayıt bilgileri geçersiz.", errors);

        // Aynı e-postayla kayıt var mı? (AnyAsync → SELECT EXISTS(...) — kaydın tamamını çekmez)
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            throw new ConflictException("Bu e-posta adresiyle zaten bir hesap var.");

        var user = new AppUser
        {
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim(),
        };

        // Şifreyi HASH'le. PasswordHasher (ASP.NET Core Identity): PBKDF2 + rastgele "salt" + binlerce tekrar.
        // Aynı şifre iki kullanıcıda bile farklı hash üretir; hash'ten şifre geri elde edilemez.
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken); // INSERT → user.Id dolar

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        // GÜVENLİK: "e-posta yok" ve "şifre yanlış" için AYNI mesajı veriyoruz.
        // Farklı mesaj verseydik, saldırgan hangi e-postaların kayıtlı olduğunu öğrenebilirdi.
        if (user is null)
            throw new UnauthorizedException("E-posta veya şifre hatalı.");

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? "");
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("E-posta veya şifre hatalı.");

        return CreateResponse(user);
    }

    public async Task<UserDto> GetUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                   ?? throw new UnauthorizedException("Kullanıcı bulunamadı.");
        return ToDto(user);
    }

    private AuthResponse CreateResponse(AppUser user)
    {
        var (token, expiresAt) = tokenService.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToDto(user));
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email, user.DisplayName);

    // "  Murat@Mail.COM " → "murat@mail.com" (büyük/küçük harf farkıyla iki hesap açılmasın)
    private static string NormalizeEmail(string? email) => (email ?? "").Trim().ToLowerInvariant();

    private static bool IsValidEmail(string email) =>
        email.Length <= 256 && MailAddress.TryCreate(email, out var address) && address.Address == email;
}
