using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace PracticeApi.Auth;

// Bound from the "Jwt" section of appsettings.json.
public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string SigningKey { get; set; } = "";   // HS256 needs at least 32 bytes
    public int ExpiryMinutes { get; set; } = 30;

    public SymmetricSecurityKey GetSecurityKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}

// Issues JWTs. In production an identity provider usually does this, and your API only *validates* tokens.
public class TokenService(IOptions<JwtOptions> options)
{
    public (string Token, DateTime ExpiresAt) CreateToken(AppUser user)
    {
        var jwt = options.Value;

        // Claims are facts about the user. Authorization rules later read these.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Username),
            new("name", user.Username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("subscription", user.Subscription),
            new("birthdate", user.BirthDate.ToString("yyyy-MM-dd")),
        };
        claims.AddRange(user.Roles.Select(role => new Claim("role", role)));

        var expiresAt = DateTime.UtcNow.AddMinutes(jwt.ExpiryMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(jwt.GetSecurityKey(), SecurityAlgorithms.HmacSha256),
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
