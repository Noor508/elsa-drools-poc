using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Auth;

/// <summary>
/// Handles user authentication: login, token refresh, and logout.
///
/// Design decisions:
///   - POST /auth/login   — returns access token + refresh token
///   - POST /auth/refresh — rotates refresh token and returns new access token
///   - POST /auth/logout  — invalidates refresh token server-side
///   - GET  /auth/me      — returns current user profile
/// </summary>
[ApiController]
[Route("api/auth")]
[Tags("Authentication")]
public class AuthController(AppDbContext db, JwtService jwt, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Authenticates a user and returns JWT access + refresh tokens.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Login([FromBody] LoginRequest req)
    {
        var user = await db.AppUsers
            .FirstOrDefaultAsync(u => u.Username == req.Username && u.IsActive);

        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            // Log failed login (without exposing which part failed — prevents user enumeration)
            logger.LogWarning("Failed login attempt for username: {Username} from IP: {Ip}",
                req.Username, HttpContext.Connection.RemoteIpAddress);
            return Unauthorized(new { message = "Invalid credentials" });
        }

        // Generate tokens
        var accessToken = jwt.GenerateAccessToken(user);
        var (refreshToken, refreshExpiry) = jwt.GenerateRefreshToken();

        // Store refresh token server-side (hashed would be more secure; plain for demo clarity)
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiresAtUtc = refreshExpiry;
        user.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        logger.LogInformation("User {Username} logged in successfully", user.Username);

        return Ok(new TokenResponse(
            accessToken,
            refreshToken,
            refreshExpiry,
            user.PublicId,
            user.Username,
            $"{user.FirstName} {user.LastName}",
            user.Roles.Split(',').Select(r => r.Trim()).ToArray()));
    }

    /// <summary>
    /// Rotates the refresh token and issues a new access token.
    /// Old refresh token is invalidated immediately — prevents replay attacks.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Refresh([FromBody] RefreshTokenRequest req)
    {
        var principal = jwt.GetPrincipalFromExpiredToken(req.AccessToken);
        if (principal is null)
            return BadRequest(new { message = "Invalid access token" });

        var userId = long.Parse(principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var user = await db.AppUsers.FindAsync(userId);

        if (user is null
            || user.RefreshToken != req.RefreshToken
            || user.RefreshTokenExpiresAtUtc < DateTime.UtcNow)
            return Unauthorized(new { message = "Invalid or expired refresh token" });

        // Rotate: generate new pair
        var accessToken = jwt.GenerateAccessToken(user);
        var (newRefresh, refreshExpiry) = jwt.GenerateRefreshToken();

        user.RefreshToken = newRefresh;
        user.RefreshTokenExpiresAtUtc = refreshExpiry;
        await db.SaveChangesAsync();

        return Ok(new TokenResponse(
            accessToken,
            newRefresh,
            refreshExpiry,
            user.PublicId,
            user.Username,
            $"{user.FirstName} {user.LastName}",
            user.Roles.Split(',').Select(r => r.Trim()).ToArray()));
    }

    /// <summary>Invalidates the user's refresh token, effectively logging them out.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var user = await db.AppUsers.FindAsync(userId);
        if (user is null) return NotFound();

        user.RefreshToken = null;
        user.RefreshTokenExpiresAtUtc = null;
        await db.SaveChangesAsync();

        logger.LogInformation("User {UserId} logged out", userId);
        return NoContent();
    }

    /// <summary>Returns the currently authenticated user's profile.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfileResponse>> Me()
    {
        var userId = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var user = await db.AppUsers.FindAsync(userId);
        if (user is null) return NotFound();

        return Ok(new UserProfileResponse(
            user.PublicId,
            user.Username,
            user.FirstName,
            user.LastName,
            user.Email,
            user.Phone,
            user.Roles.Split(',').Select(r => r.Trim()).ToArray(),
            user.BranchCode,
            user.LastLoginAtUtc));
    }
}

// ── Request / Response DTOs ───────────────────────────────────────────────────

public record LoginRequest(string Username, string Password);

public record RefreshTokenRequest(string AccessToken, string RefreshToken);

public record TokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    Guid UserId,
    string Username,
    string FullName,
    string[] Roles);

public record UserProfileResponse(
    Guid PublicId,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string[] Roles,
    string? BranchCode,
    DateTime? LastLoginAt);
