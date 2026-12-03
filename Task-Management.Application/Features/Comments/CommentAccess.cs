using Task_Management.Application.Common;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Specifications.Projects;

namespace Task_Management.Application.Features.Comments;

// Shared access rule for everything inside a task (comments, attachments,
// checklist, history). A user may read/write there iff they participate in the
// task's project (space owner, space member, or project-level share), or are
// the Super Admin (any project outside a Personal List).
internal static class CommentAccess
{
    public static async Task<bool> CanAccessProject(IUnitOfWork unitOfWork, int projectId, int userId)
    {
        var seeAll = await SuperAdminAccess.IsSuperAdminAsync(unitOfWork, userId);
        var project = await unitOfWork.Repository<Project>()
            .GetEntityWithSpec(new AccessibleProjectSpecification(projectId, userId, seeAll));
        return project is not null;
    }
}
