using System.Security.Cryptography;
using System.Text;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Specifications.Auth;

namespace Task_Management.Application.Features.Auth;

// Rules for the 6-digit "change password with an emailed code" flow, in one place.
public static class PasswordChangeCodes
{
    // How long an emailed code works.
    public const int LifetimeMinutes = 10;

    // Wait this long before another code can be sent (stops inbox flooding).
    public const int ResendCooldownSeconds = 60;

    // Wrong guesses allowed before the code stops working. With 1,000,000
    // possible codes, 5 guesses give a 1 in 200,000 chance per code.
    public const int MaxAttempts = 5;

    public static string NewCode() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    // The user's id is mixed in so equal codes of different people hash differently.
    public static string Hash(int userId, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId}:{code}"))).ToLowerInvariant();

    // Compares in constant time, so response timing reveals nothing about the code.
    public static bool Matches(PasswordChangeCode stored, int userId, string code) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(stored.CodeHash),
            Encoding.ASCII.GetBytes(Hash(userId, code)));

    // Switches off every code the user still has open. Call before
    // _unitOfWork.CompleteAsync() so it's saved in the same step.
    public static async Task CloseOpenAsync(IUnitOfWork unitOfWork, int userId)
    {
        var repo = unitOfWork.Repository<PasswordChangeCode>();
        var open = await repo.ListAsync(new OpenPasswordChangeCodesForUserSpecification(userId));
        foreach (var code in open)
        {
            code.UsedAtUtc = DateTime.UtcNow;
            repo.Update(code);
        }
    }
}
