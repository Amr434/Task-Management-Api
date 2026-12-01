using MediatR;
using Task_Management.Application.Features.Users.DTOs;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Enums;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Shared;

namespace Task_Management.Application.Features.Users.Commands;

// Sets a user's position (PMO, PM, ...). It's a label only, so the usual
// "who may manage whom" rules decide who can change it.
public class UpdateUserJobTitleCommand : IRequest<Result<ManagedUserDto>>
{
    public int ActorId { get; set; }
    public int TargetUserId { get; set; }
    public int JobTitle { get; set; }

    public UpdateUserJobTitleCommand(int actorId, int targetUserId, int jobTitle)
    {
        ActorId = actorId;
        TargetUserId = targetUserId;
        JobTitle = jobTitle;
    }
}

public class UpdateUserJobTitleCommandHandler : IRequestHandler<UpdateUserJobTitleCommand, Result<ManagedUserDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserJobTitleCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ManagedUserDto>> Handle(UpdateUserJobTitleCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(JobTitle), request.JobTitle))
        {
            return Result.Failure<ManagedUserDto>(new Error("Users.InvalidJobTitle", "Unknown position."));
        }

        var actorResult = await UserManagementRules.LoadActiveManagerAsync(_unitOfWork, request.ActorId);
        if (actorResult.IsFailure)
        {
            return Result.Failure<ManagedUserDto>(actorResult.Error);
        }
        var actor = actorResult.Value;

        var targetResult = await UserManagementRules.LoadManageableTargetAsync(_unitOfWork, actor, request.TargetUserId);
        if (targetResult.IsFailure)
        {
            return Result.Failure<ManagedUserDto>(targetResult.Error);
        }
        var target = targetResult.Value;

        target.JobTitle = (JobTitle)request.JobTitle;
        _unitOfWork.Repository<User>().Update(target);
        await _unitOfWork.CompleteAsync();

        return Result.Success(UserManagementRules.ToManagedDto(target, actor));
    }
}
