using MediatR;
using Task_Management.Application.Features.Auth;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Enums;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Shared;
using Task_Management.Domain.Specifications;
using Task_Management.Domain.Specifications.Users;

namespace Task_Management.Application.Features.Users.Commands;

// Permanently deletes a user, following the same "who may manage whom" rules
// as deactivating (Super Admin: Admins and Members, Admin: Members; never
// yourself or the Super Admin). It can't be undone.
//
// The user's row is kept, emptied, so the comments, history and tasks that
// point at it still work and show "Deleted user". Everything else goes:
//   - name, email, password, picture and position are wiped; they can never
//     sign in again and the email can be used for a new account;
//   - they leave every space, project and task assignment;
//   - their sessions, notifications, password links/codes, read markers and
//     invitations are deleted, and comments assigned to them are unassigned;
//   - their personal space is deleted;
//   - shared spaces, dashboards and tasks they own or created pass to the
//     person deleting them, so nobody loses access to the work.
public class DeleteUserCommand : IRequest<Result<bool>>
{
    public int ActorId { get; set; }
    public int TargetUserId { get; set; }

    public DeleteUserCommand(int actorId, int targetUserId)
    {
        ActorId = actorId;
        TargetUserId = targetUserId;
    }
}

public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, Result<bool>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFileStorageService _storage;

    public DeleteUserCommandHandler(IUnitOfWork unitOfWork, IFileStorageService storage)
    {
        _unitOfWork = unitOfWork;
        _storage = storage;
    }

    public async Task<Result<bool>> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var actorResult = await UserManagementRules.LoadActiveManagerAsync(_unitOfWork, request.ActorId);
        if (actorResult.IsFailure) return Result.Failure<bool>(actorResult.Error);
        var actor = actorResult.Value;

        var targetResult = await UserManagementRules.LoadManageableTargetAsync(_unitOfWork, actor, request.TargetUserId);
        if (targetResult.IsFailure) return Result.Failure<bool>(targetResult.Error);
        var target = targetResult.Value;
        if (target.IsDeleted) return Result.Failure<bool>(new Error("Users.NotFound", "User not found."));

        var id = target.Id;

        // ---- Memberships ----
        foreach (var space in await _unitOfWork.Repository<Space>().ListAsync(new SpacesWithMemberSpecification(id)))
        {
            space.Members.Remove(space.Members.First(m => m.Id == id));
        }
        foreach (var project in await _unitOfWork.Repository<Project>().ListAsync(new ProjectsWithMemberSpecification(id)))
        {
            project.Members.Remove(project.Members.First(m => m.Id == id));
        }
        foreach (var task in await _unitOfWork.Repository<TaskItem>().ListAsync(new TasksWithAssigneeSpecification(id)))
        {
            task.Assignees.Remove(task.Assignees.First(a => a.Id == id));
        }

        // ---- What they own passes to the person deleting them ----
        var spaces = _unitOfWork.Repository<Space>();
        foreach (var space in await spaces.ListAsync(new BaseSpecification<Space>(s => s.OwnerId == id)))
        {
            if (space.IsPersonal)
            {
                await DeleteSpaceAsync(space);
            }
            else
            {
                space.OwnerId = actor.Id;
                spaces.Update(space);
            }
        }

        var dashboards = _unitOfWork.Repository<Dashboard>();
        foreach (var dashboard in await dashboards.ListAsync(new BaseSpecification<Dashboard>(d => d.OwnerId == id)))
        {
            dashboard.OwnerId = actor.Id;
            dashboards.Update(dashboard);
        }

        // Only a task's creator may delete it, so their tasks would otherwise
        // become impossible to delete.
        var tasks = _unitOfWork.Repository<TaskItem>();
        foreach (var task in await tasks.ListAsync(new BaseSpecification<TaskItem>(t => t.CreatedById == id)))
        {
            task.CreatedById = actor.Id;
            tasks.Update(task);
        }

        var comments = _unitOfWork.Repository<Comment>();
        foreach (var comment in await comments.ListAsync(new BaseSpecification<Comment>(c => c.AssignedToId == id)))
        {
            comment.AssignedToId = null;
            comments.Update(comment);
        }

        // ---- Personal records ----
        await DeleteAllAsync(new BaseSpecification<RefreshToken>(t => t.UserId == id));
        await DeleteAllAsync(new BaseSpecification<PasswordResetToken>(t => t.UserId == id));
        await DeleteAllAsync(new BaseSpecification<PasswordChangeCode>(c => c.UserId == id));
        await DeleteAllAsync(new BaseSpecification<Notification>(n => n.UserId == id));
        await DeleteAllAsync(new BaseSpecification<CommentRead>(r => r.UserId == id));
        await DeleteAllAsync(new BaseSpecification<Invitation>(i => i.InviteeId == id || i.InviterId == id));

        // ---- Wipe the account itself ----
        var avatarPath = target.AvatarPath;
        target.FirstName = "Deleted";
        target.LastName = "user";
        // Unique and undeliverable (.invalid is reserved), so the real address is free again.
        target.Email = $"deleted-user-{id}@deleted.invalid";
        target.PasswordHash = string.Empty;
        target.AvatarPath = null;
        target.JobTitle = JobTitle.None;
        target.Role = UserRole.Member;
        target.IsActive = false;
        target.MustChangePassword = false;
        target.IsDeleted = true;
        target.DeletedAtUtc = DateTime.UtcNow;
        _unitOfWork.Repository<User>().Update(target);

        await _unitOfWork.CompleteAsync();

        // The picture file goes last, once the database no longer points at it.
        if (!string.IsNullOrEmpty(avatarPath))
        {
            try { _storage.Delete(avatarPath); } catch { /* an orphaned file is harmless */ }
        }

        return Result.Success(true);
    }

    private async Task DeleteAllAsync<T>(BaseSpecification<T> spec) where T : BaseEntity
    {
        var repo = _unitOfWork.Repository<T>();
        foreach (var item in await repo.ListAsync(spec))
        {
            repo.Delete(item);
        }
    }

    // Same as deleting a space by hand: its invitations first, then the space
    // (its projects, tasks and dashboards go with it).
    private async Task DeleteSpaceAsync(Space space)
    {
        var projectIds = (await _unitOfWork.Repository<Project>()
                .ListAsync(new BaseSpecification<Project>(p => p.SpaceId == space.Id)))
            .Select(p => p.Id)
            .ToList();
        await DeleteAllAsync(new BaseSpecification<Invitation>(i =>
            i.SpaceId == space.Id || (i.ProjectId.HasValue && projectIds.Contains(i.ProjectId.Value))));
        _unitOfWork.Repository<Space>().Delete(space);
    }
}
