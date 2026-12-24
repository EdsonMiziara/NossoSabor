using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Users;

namespace NossoSabor.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public const int MinKeyLength = 32;
    public const string SecurityStampClaim = "stamp";

    public string Issuer { get; set; } = "NossoSabor";
    public string Audience { get; set; } = "NossoSabor";

    /// <summary>Chave simétrica (mín. 32 caracteres). Em produção vem do Key Vault / App Settings.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpirationHours { get; set; } = 12;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));
}

internal sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public AccessToken CreateFor(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddHours(_options.ExpirationHours);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(_options.SigningKey, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email.Value),
                new Claim(JwtRegisteredClaimNames.Name, user.DisplayName),
                new Claim(JwtOptions.SecurityStampClaim, user.SecurityStamp.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            ]),
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
