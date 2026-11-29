using System.Text;
using MarketTracker.API.Services;
using MarketTracker.Application.Auth;
using MarketTracker.Application.Common;
using MarketTracker.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace MarketTracker.API.Extensions;

// API katmanının kimlik doğrulama ayarları. Program.cs'te tek satır: builder.Services.AddJwtAuthentication(...)
public static class AuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        // Anahtar çok kısaysa (ya da hiç yoksa) API'yi BAŞLATMA. Zayıf anahtar = herkes sahte token üretebilir.
        if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
            throw new InvalidOperationException(
                "JWT anahtarı (Jwt:Key) en az 32 karakter olmalı. Geliştirmede appsettings.Development.json'a, " +
                "sunucuda Jwt__Key ortam değişkenine yaz.");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Gelen token'ı nasıl doğrulayacağız?
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,            // bizim API'miz mi üretmiş?
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,          // bizim istemcilerimiz için mi?
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,          // süresi dolmuş mu?
                    ClockSkew = TimeSpan.FromMinutes(1),
                    ValidateIssuerSigningKey = true,  // imza bizim gizli anahtarımızla mı atılmış?
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                };

                // Token yok/geçersizse ASP.NET boş bir 401 döner. Biz onu da ApiResponse kalıbına çeviriyoruz.
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse(); // varsayılan cevabı iptal et, kendimiz yazacağız
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse<object>.Fail("Bu işlem için giriş yapmalısın (geçerli bir token gönder)."));
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse<object>.Fail("Bu işlem için yetkin yok."));
                    },
                };
            });

        services.AddAuthorization();

        // ICurrentUser → token'dan kullanıcı Id'sini okuyan sınıf (HttpContext'e ihtiyaç duyduğu için API katmanında).
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }

    // Scalar test ekranında "Authentication" alanı çıksın: token'ı bir kere yapıştır, tüm isteklerde gönderilsin.
    public static IServiceCollection AddOpenApiWithJwt(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "/api/auth/login'den aldığın token'ı yapıştır.",
                };

                document.Security ??= new List<OpenApiSecurityRequirement>();
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>(),
                });

                return Task.CompletedTask;
            });
        });

        return services;
    }
}
