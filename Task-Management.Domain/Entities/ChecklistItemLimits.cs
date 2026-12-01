namespace Task_Management.Domain.Entities;

public static class ChecklistItemLimits
{
    public const int TextMaxLength = 500;
    // Per task: plenty for a checklist, and keeps one task from growing without bound.
    public const int MaxItemsPerTask = 200;
}
