using Task_Management.Domain.Entities;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Specifications;

namespace Task_Management.Application.Features.Projects;

// Deleting a project (or a space, which deletes its projects) lets the
// database delete their tasks in one go. SQL Server refuses that while
// subtasks still point at their parent task (FK_TaskItems_TaskItems_ParentTaskId
// can't cascade), so the subtasks are unlinked first and that is saved on its own.
internal static class ProjectDeletion
{
    public static async Task DetachSubtasksAsync(IUnitOfWork unitOfWork, IReadOnlyCollection<int> projectIds)
    {
        if (projectIds.Count == 0) return;

        var repo = unitOfWork.Repository<TaskItem>();
        var subtasks = await repo.ListAsync(new BaseSpecification<TaskItem>(
            t => projectIds.Contains(t.ProjectId) && t.ParentTaskId != null));
        if (subtasks.Count == 0) return;

        foreach (var task in subtasks)
        {
            task.ParentTaskId = null;
            repo.Update(task);
        }
        await unitOfWork.CompleteAsync();
    }

    // Deletes a space with everything in it: its invitations, then the space
    // (its projects, tasks and dashboards go with it in the database).
    public static async Task DeleteSpaceAsync(IUnitOfWork unitOfWork, Space space)
    {
        var projectIds = (await unitOfWork.Repository<Project>()
                .ListAsync(new BaseSpecification<Project>(p => p.SpaceId == space.Id)))
            .Select(p => p.Id)
            .ToList();

        await DetachSubtasksAsync(unitOfWork, projectIds);

        var invitations = unitOfWork.Repository<Invitation>();
        foreach (var inv in await invitations.ListAsync(new BaseSpecification<Invitation>(i =>
                     i.SpaceId == space.Id || (i.ProjectId.HasValue && projectIds.Contains(i.ProjectId.Value)))))
        {
            invitations.Delete(inv);
        }

        unitOfWork.Repository<Space>().Delete(space);
        await unitOfWork.CompleteAsync();
    }
}
