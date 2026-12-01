using Task_Management.Domain.Entities;

namespace Task_Management.Domain.Specifications.Tasks;

// A task's checklist in display order, with who ticked each item.
public class ChecklistItemsByTaskSpecification : BaseSpecification<ChecklistItem>
{
    public ChecklistItemsByTaskSpecification(int taskId) : base(c => c.TaskItemId == taskId)
    {
        AddInclude(c => c.CompletedBy!);
        AddOrderBy(c => c.Order);
    }
}
