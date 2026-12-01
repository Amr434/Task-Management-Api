namespace Task_Management.Domain.Entities;

// A 6-digit code emailed to a signed-in user who wants to change their
// password but doesn't remember the current one. Only a hash of the code is
// stored. A code works once, expires quickly, and stops working after a few
// wrong guesses.
public class PasswordChangeCode : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public int FailedAttempts { get; set; }
    // Set when the code stops working: it was used, replaced by a newer code,
    // guessed wrong too often, or the password changed another way.
    public DateTime? UsedAtUtc { get; set; }
}
