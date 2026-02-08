using System.Security.Claims;

namespace ClinicApp.Shared.Token
{
    public interface IJwtService
    {
        string GenerateAccessToken(IEnumerable<Claim> claims);
        string GenerateRefreshToken();
    }
}
