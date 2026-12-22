using System.ComponentModel.DataAnnotations.Schema;

namespace Task5Users.Models;

// NOTE: this class mirrors the users table
[Table("users")]
public class User
{
    [Column("id")] public int Id { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    [Column("email")] public string Email { get; set; } = "";
    [Column("password_hash")] public string PasswordHash { get; set; } = "";
    [Column("is_blocked")] public bool IsBlocked { get; set; }
    [Column("email_verified_at")] public DateTime? EmailVerifiedAt { get; set; }
    [Column("registered_at")] public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    [Column("last_login_at")] public DateTime? LastLoginAt { get; set; }
    [Column("verification_token")] public string? VerificationToken { get; set; }

    // NOTA BENE: status is calculated, there is no status column in the database
    [NotMapped]
    public string Status => IsBlocked ? "Blocked" : EmailVerifiedAt != null ? "Active" : "Unverified";
}
