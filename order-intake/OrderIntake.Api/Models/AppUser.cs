namespace OrderIntake.Api.Models;

/// <summary>
/// Application user — the person who logs in to the system.
/// Roles are stored as a comma-separated claim; keep it simple for a monolith.
/// </summary>
public class AppUser
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Username used at login (must be unique).</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>BCrypt hashed password — never store plain text.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }

    /// <summary>
    /// Comma-separated roles, e.g. "Admin,TitleOfficer".
    /// Roles map to NCS org chart: Admin, TitleOfficer, Underwriter, Closer, Manager.
    /// </summary>
    public string Roles { get; set; } = "TitleOfficer";

    /// <summary>Branch/office the user belongs to.</summary>
    public string? BranchCode { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Opaque refresh token stored server-side for token rotation.</summary>
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresAtUtc { get; set; }
}
