using MediatR;
using Task_Management.Application.Common.Interfaces;
using Task_Management.Application.Features.Auth.DTOs;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Shared;
using Task_Management.Domain.Specifications.Auth;

namespace Task_Management.Application.Features.Auth.Commands;

// Sets a new password for the signed-in user using the 6-digit code emailed by
// SendPasswordChangeCodeCommand, instead of their current password.
public class ChangePasswordWithCodeCommand : IRequest<Result<bool>>
{
    public int UserId { get; set; }
    public ChangePasswordWithCodeDto Dto { get; set; }

    public ChangePasswordWithCodeCommand(int userId, ChangePasswordWithCodeDto dto)
    {
        UserId = userId;
        Dto = dto;
    }
}

public class ChangePasswordWithCodeCommandHandler : IRequestHandler<ChangePasswordWithCodeCommand, Result<bool>>
{
    private static readonly Error InvalidCode =
        new("Auth.InvalidCode", "This code is wrong or has expired. Check the email or ask for a new code.");
    private static readonly Error TooManyAttempts =
        new("Auth.CodeLocked", "Too many wrong codes. Please ask for a new code.");

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasherService _hasher;

    public ChangePasswordWithCodeCommandHandler(IUnitOfWork unitOfWork, IPasswordHasherService hasher)
    {
        _unitOfWork = unitOfWork;
        _hasher = hasher;
    }

    public async Task<Result<bool>> Handle(ChangePasswordWithCodeCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Dto.NewPassword) || request.Dto.NewPassword.Length < 8)
        {
            return Result.Failure<bool>(new Error("Auth.WeakPassword", "New password must be at least 8 characters."));
        }

        var userRepo = _unitOfWork.Repository<User>();
        var user = await userRepo.GetByIdAsync(request.UserId);
        if (user is null || !user.IsActive)
        {
            return Result.Failure<bool>(new Error("Auth.UserNotFound", "User not found."));
        }

        var now = DateTime.UtcNow;
        var codes = _unitOfWork.Repository<PasswordChangeCode>();
        var open = await codes.ListAsync(new OpenPasswordChangeCodesForUserSpecification(user.Id));
        var current = open.Where(c => c.ExpiresAtUtc > now).OrderByDescending(c => c.CreatedAtUtc).FirstOrDefault();
        if (current is null)
        {
            return Result.Failure<bool>(InvalidCode);
        }

        var entered = new string((request.Dto.Code ?? string.Empty).Where(char.IsDigit).ToArray());
        if (entered.Length != 6 || !PasswordChangeCodes.Matches(current, user.Id, entered))
        {
            current.FailedAttempts++;
            var locked = current.FailedAttempts >= PasswordChangeCodes.MaxAttempts;
            if (locked)
            {
                current.UsedAtUtc = now;
            }
            codes.Update(current);
            await _unitOfWork.CompleteAsync();
            return Result.Failure<bool>(locked ? TooManyAttempts : InvalidCode);
        }

        user.PasswordHash = _hasher.Hash(user, request.Dto.NewPassword);
        user.MustChangePassword = false;
        userRepo.Update(user);
        // This code, any other open code and any emailed reset link stop working.
        await PasswordResetTokens.CloseOpenAsync(_unitOfWork, user.Id);
        await _unitOfWork.CompleteAsync();

        return Result.Success(true);
    }
}
