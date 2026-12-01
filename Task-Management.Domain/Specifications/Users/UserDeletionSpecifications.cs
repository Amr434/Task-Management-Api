using Task_Management.Domain.Entities;

namespace Task_Management.Domain.Specifications.Users;

// What has to be loaded to delete a user (see DeleteUserCommand).

public class SpacesWithMemberSpecification : BaseSpecification<Space>
{
    public SpacesWithMemberSpecification(int userId) : base(s => s.Members.Any(m => m.Id == userId))
    {
        AddInclude(s => s.Members);
    }
}

public class ProjectsWithMemberSpecification : BaseSpecification<Project>
{
    public ProjectsWithMemberSpecification(int userId) : base(p => p.Members.Any(m => m.Id == userId))
    {
        AddInclude(p => p.Members);
    }
}

public class TasksWithAssigneeSpecification : BaseSpecification<TaskItem>
{
    public TasksWithAssigneeSpecification(int userId) : base(t => t.Assignees.Any(a => a.Id == userId))
    {
        AddInclude(t => t.Assignees);
    }
}
