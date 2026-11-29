using System.Security.Claims;
using MarketTracker.Application.Auth;
using MarketTracker.Application.Common.Exceptions;

namespace MarketTracker.API.Services;

// CurrentUser = ICurrentUser'ın uygulaması: isteği yapan kullanıcının Id'sini token'dan okur.
//
// IHttpContextAccessor: o anki HTTP isteğine (HttpContext) her yerden erişmeyi sağlar.
// JWT doğrulandıktan sonra token'daki bilgiler HttpContext.User içine "claim" olarak konur.
public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public int Id
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;

            // Token'daki "sub" (subject) = kullanıcı Id. ASP.NET bunu bazen NameIdentifier olarak da adlandırır;
            // ikisine de bakıyoruz.
            var value = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub");

            return int.TryParse(value, out var id)
                ? id
                : throw new UnauthorizedException("Bu işlem için giriş yapmalısın.");
        }
    }
}
