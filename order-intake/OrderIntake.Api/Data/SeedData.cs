using OrderIntake.Api.Models;

namespace OrderIntake.Api.Data;

/// <summary>
/// Seeds the database with demo users and reference data for the manager demo.
/// Called at startup when the database is empty.
///
/// Demo users (all passwords: "Demo1234!"):
///   admin       / Admin              — Full system access
///   manager1    / Manager            — Approvals, file closure
///   titleofficer/ TitleOfficer       — Stages 1-9
///   underwriter1/ Underwriter        — Underwriting decisions
///   closer1     / Closer             — Stages 10-17
/// </summary>
public static class SeedData
{
    public static async Task SeedAsync(AppDbContext db)
    {
        // Only seed if no users exist
        if (db.AppUsers.Any()) return;

        const string demoPassword = "Demo1234!";
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(demoPassword);

        var users = new[]
        {
            new AppUser
            {
                Username = "admin",
                PasswordHash = passwordHash,
                FirstName = "System",
                LastName = "Administrator",
                Email = "admin@ncs-tps.com",
                Roles = "Admin,Manager,TitleOfficer,Underwriter,Closer",
                BranchCode = "HQ",
                IsActive = true
            },
            new AppUser
            {
                Username = "manager1",
                PasswordHash = passwordHash,
                FirstName = "Sarah",
                LastName = "Johnson",
                Email = "sarah.johnson@ncs-tps.com",
                Phone = "212-555-0101",
                Roles = "Manager",
                BranchCode = "NYC",
                IsActive = true
            },
            new AppUser
            {
                Username = "titleofficer1",
                PasswordHash = passwordHash,
                FirstName = "Michael",
                LastName = "Chen",
                Email = "michael.chen@ncs-tps.com",
                Phone = "212-555-0102",
                Roles = "TitleOfficer",
                BranchCode = "NYC",
                IsActive = true
            },
            new AppUser
            {
                Username = "underwriter1",
                PasswordHash = passwordHash,
                FirstName = "Jessica",
                LastName = "Williams",
                Email = "jessica.williams@ncs-tps.com",
                Phone = "212-555-0103",
                Roles = "Underwriter",
                BranchCode = "NYC",
                IsActive = true
            },
            new AppUser
            {
                Username = "closer1",
                PasswordHash = passwordHash,
                FirstName = "David",
                LastName = "Martinez",
                Email = "david.martinez@ncs-tps.com",
                Phone = "212-555-0104",
                Roles = "Closer",
                BranchCode = "NYC",
                IsActive = true
            }
        };

        db.AppUsers.AddRange(users);
        await db.SaveChangesAsync();
    }
}
