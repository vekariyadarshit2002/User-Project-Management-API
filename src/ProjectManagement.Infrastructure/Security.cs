using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using ProjectManagement.Application;
using ProjectManagement.Domain;
namespace ProjectManagement.Infrastructure;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "ProjectManagement";
    public string Audience { get; set; } = "ProjectManagement.Client";
    public string Key { get; set; } = "";
    public int ExpirationMinutes { get; set; } = 30;
}
public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<AppUser> _hasher = new();
    private readonly AppUser _dummy = new();
    private readonly string _dummyHash;
    public PasswordService() => _dummyHash = _hasher.HashPassword(_dummy, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    public string Hash(AppUser user, string password) => _hasher.HashPassword(user, password);
    public bool Verify(AppUser user, string password, out bool needsRehash)
    {
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        needsRehash = result == PasswordVerificationResult.SuccessRehashNeeded;
        return result != PasswordVerificationResult.Failed;
    }
    public void VerifyDummy(string password) => _ = _hasher.VerifyHashedPassword(_dummy, _dummyHash, password);
}
public sealed class TokenService(JwtOptions options) : ITokenService
{
    public TokenDto Issue(AppUser user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(options.ExpirationMinutes);
        var claims = new[] {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new Claim("role", user.Role.ToString()),
            new Claim("stamp", user.SecurityStamp.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(options.Issuer, options.Audience, claims, now, expires, credentials);
        return new(new JwtSecurityTokenHandler().WriteToken(token), expires, "Bearer", user.Role);
    }
}
