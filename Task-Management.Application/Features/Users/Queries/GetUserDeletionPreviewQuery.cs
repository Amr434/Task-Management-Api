using MediatR;
using Task_Management.Application.Features.Users.DTOs;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Shared;
using Task_Management.Domain.Specifications;

namespace Task_Management.Application.Features.Users.Queries;

// What deleting a user would do, so the confirmation can warn first: how many
// tasks in their Personal List would be deleted for good (and how many of
// those are subtasks), and what would be moved to the person deleting them.
// Same permission as the delete itself.
public class GetUserDeletionPreviewQuery : IRequest<Result<UserDeletionPreviewDto>>
{
    public int ActorId { get; set; }
    public int TargetUserId { get; set; }

    public GetUserDeletionPreviewQuery(int actorId, int targetUserId)
    {
        ActorId = actorId;
        TargetUserId = targetUserId;
    }
}

public class GetUserDeletionPreviewQueryHandler : IRequestHandler<GetUserDeletionPreviewQuery, Result<UserDeletionPreviewDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUserDeletionPreviewQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserDeletionPreviewDto>> Handle(GetUserDeletionPreviewQuery request, CancellationToken cancellationToken)
    {
        var actorResult = await UserManagementRules.LoadActiveManagerAsync(_unitOfWork, request.ActorId);
        if (actorResult.IsFailure) return Result.Failure<UserDeletionPreviewDto>(actorResult.Error);

        var targetResult = await UserManagementRules.LoadManageableTargetAsync(_unitOfWork, actorResult.Value, request.TargetUserId);
        if (targetResult.IsFailure) return Result.Failure<UserDeletionPreviewDto>(targetResult.Error);
        var id = targetResult.Value.Id;

        var tasks = _unitOfWork.Repository<TaskItem>();
        var personalTasks = await tasks.CountAsync(new BaseSpecification<TaskItem>(
            t => t.Project!.Space!.OwnerId == id && t.Project.Space.IsPersonal));
        var personalSubtasks = await tasks.CountAsync(new BaseSpecification<TaskItem>(
            t => t.Project!.Space!.OwnerId == id && t.Project.Space.IsPersonal && t.ParentTaskId != null));
        var tasksToTransfer = await tasks.CountAsync(new BaseSpecification<TaskItem>(
            t => t.CreatedById == id && !(t.Project!.Space!.OwnerId == id && t.Project.Space.IsPersonal)));
        var spacesToTransfer = await _unitOfWork.Repository<Space>().CountAsync(new BaseSpecification<Space>(
            s => s.OwnerId == id && !s.IsPersonal));
        var comments = await _unitOfWork.Repository<Comment>().CountAsync(new BaseSpecification<Comment>(
            c => c.UserId == id && !(c.TaskItem!.Project!.Space!.OwnerId == id && c.TaskItem.Project.Space.IsPersonal)));

        return Result.Success(new UserDeletionPreviewDto
        {
            PersonalTasks = personalTasks,
            PersonalSubtasks = personalSubtasks,
            SpacesToTransfer = spacesToTransfer,
            TasksToTransfer = tasksToTransfer,
            CommentsKept = comments,
        });
    }
}
