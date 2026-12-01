using MediatR;
using Task_Management.Application.Common.Interfaces;
using Task_Management.Application.Features.Auth.DTOs;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Shared;
using Task_Management.Domain.Specifications.Auth;

namespace Task_Management.Application.Features.Auth.Commands;

// A signed-in user who doesn't remember their current password asks for a
// 6-digit code by email, then uses it to choose a new password
// (ChangePasswordWithCodeCommand). A new code replaces any earlier one.
public class SendPasswordChangeCodeCommand : IRequest<Result<PasswordChangeCodeSentDto>>
{
    public int UserId { get; set; }

    public SendPasswordChangeCodeCommand(int userId)
    {
        UserId = userId;
    }
}

public class SendPasswordChangeCodeCommandHandler : IRequestHandler<SendPasswordChangeCodeCommand, Result<PasswordChangeCodeSentDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAccountNotifier _notifier;

    public SendPasswordChangeCodeCommandHandler(IUnitOfWork unitOfWork, IAccountNotifier notifier)
    {
        _unitOfWork = unitOfWork;
        _notifier = notifier;
    }

    public async Task<Result<PasswordChangeCodeSentDto>> Handle(SendPasswordChangeCodeCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(request.UserId);
        if (user is null || !user.IsActive)
        {
            return Result.Failure<PasswordChangeCodeSentDto>(new Error("Auth.UserNotFound", "User not found."));
        }

        var now = DateTime.UtcNow;
        var codes = _unitOfWork.Repository<PasswordChangeCode>();
        var open = await codes.ListAsync(new OpenPasswordChangeCodesForUserSpecification(user.Id));

        var latest = open.Where(c => c.ExpiresAtUtc > now).OrderByDescending(c => c.CreatedAtUtc).FirstOrDefault();
        if (latest is not null)
        {
            var waitSeconds = (int)Math.Ceiling(
                (latest.CreatedAtUtc.AddSeconds(PasswordChangeCodes.ResendCooldownSeconds) - now).TotalSeconds);
            if (waitSeconds > 0)
            {
                return Result.Failure<PasswordChangeCodeSentDto>(new Error("Auth.CodeCooldown",
                    $"A code was just sent. Please wait {waitSeconds} seconds before asking for another one."));
            }
        }

        // Only the newest code works.
        await PasswordChangeCodes.CloseOpenAsync(_unitOfWork, user.Id);

        var code = PasswordChangeCodes.NewCode();
        codes.Add(new PasswordChangeCode
        {
            UserId = user.Id,
            CodeHash = PasswordChangeCodes.Hash(user.Id, code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(PasswordChangeCodes.LifetimeMinutes)
        });
        await _unitOfWork.CompleteAsync();

        await _notifier.PasswordChangeCodeAsync(user.Email, user.FirstName, code, PasswordChangeCodes.LifetimeMinutes);

        return Result.Success(new PasswordChangeCodeSentDto
        {
            Email = user.Email,
            ExpiresInMinutes = PasswordChangeCodes.LifetimeMinutes,
            ResendAfterSeconds = PasswordChangeCodes.ResendCooldownSeconds
        });
    }
}
