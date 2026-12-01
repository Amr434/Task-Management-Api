using Task_Management.Domain.Entities;

namespace Task_Management.Domain.Specifications.Auth;

// A user's emailed password-change codes that haven't been used or switched off
// yet (they may still have expired; callers check ExpiresAtUtc where it matters).
public class OpenPasswordChangeCodesForUserSpecification : BaseSpecification<PasswordChangeCode>
{
    public OpenPasswordChangeCodesForUserSpecification(int userId)
        : base(c => c.UserId == userId && c.UsedAtUtc == null)
    {
    }
}
