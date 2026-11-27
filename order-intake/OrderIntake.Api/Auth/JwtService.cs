using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Auth;

/// <summary>
/// Generates and validates JWT access tokens and opaque refresh tokens.
///
/// Manager context — why JWT?
///   - Stateless: the server does not store session state; any instance can validate a token
///   - Roles embedded as claims: "Admin", "TitleOfficer", "Underwriter", "Closer", "Manager"
///   - Short-lived access token (60 min) + long-lived refresh token (7 days) for security
///   - Refresh tokens are stored server-side (AppUser.RefreshToken) and rotated on each use
/// </summary>
public class JwtService(IConfiguration config)
{
    private readonly string _secret = config["Jwt:Secret"]
        ?? throw new InvalidOperationException("Jwt:Secret is required in appsettings");
    private readonly string _issuer = config["Jwt:Issuer"] ?? "NCS-TPS";
    private readonly string _audience = config["Jwt:Audience"] ?? "NCS-TPS-Client";
    private readonly int _accessTokenMinutes = int.Parse(config["Jwt:AccessTokenMinutes"] ?? "60");
    private readonly int _refreshTokenDays = int.Parse(config["Jwt:RefreshTokenDays"] ?? "7");

    /// <summary>
    /// Creates a signed JWT access token embedding the user's id, username, email, and roles.
    /// The token is valid for AccessTokenMinutes (default 60).
    /// </summary>
    public string GenerateAccessToken(AppUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new("publicId", user.PublicId.ToString()),
            new("branchCode", user.BranchCode ?? ""),
            new("fullName", $"{user.FirstName} {user.LastName}")
        };

        // Add each role as a separate claim — works with [Authorize(Roles = "Admin,Manager")]
        foreach (var role in user.Roles.Split(',', StringSplitOptions.RemoveEmptyEntries))
            claims.Add(new Claim(ClaimTypes.Role, role.Trim()));

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_accessTokenMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Creates a cryptographically random opaque refresh token (256-bit).
    /// Stored hashed in the database; returned plaintext to client once.
    /// </summary>
    public (string token, DateTime expiresAt) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return (Convert.ToBase64String(bytes), DateTime.UtcNow.AddDays(_refreshTokenDays));
    }

    /// <summary>Reads the principal from an EXPIRED token (used during refresh flow).</summary>
    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidIssuer = _issuer,
            ValidAudience = _audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateLifetime = false  // Allow expired tokens during refresh
        };

        try
        {
            var principal = new JwtSecurityTokenHandler()
                .ValidateToken(token, validationParams, out var securityToken);

            if (securityToken is not JwtSecurityToken jwt ||
                !jwt.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
                return null;

            return principal;
        }
        catch
        {
            return null;
        }
    }
}
