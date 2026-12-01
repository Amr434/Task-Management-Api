using Task_Management.Domain.Entities;

namespace Task_Management.Domain.Specifications.Tasks;

public class TasksWithDetailsSpecification : BaseSpecification<TaskItem>
{
    public TasksWithDetailsSpecification(int projectId) : base(t => t.ProjectId == projectId)
    {
        AddInclude(t => t.Tags);
        AddInclude(t => t.Assignees);
        AddInclude(t => t.Comments);
        AddInclude(t => t.Attachments);
        AddInclude(t => t.ChecklistItems); // for the "2/5" progress on cards

        // Order by Order integer field
        AddOrderBy(t => t.Order);
    }
}
