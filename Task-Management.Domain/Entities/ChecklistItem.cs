namespace Task_Management.Domain.Entities;

// One tick-box line in a task's checklist: lighter than a subtask, with no
// assignee, status or due date of its own.
public class ChecklistItem : BaseEntity
{
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }

    public string Text { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    // Position in the list, 0 first.
    public int Order { get; set; }

    // Who ticked it and when (null while not done).
    public int? CompletedById { get; set; }
    public User? CompletedBy { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
