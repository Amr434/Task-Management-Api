using Task_Management.Domain.Enums;

namespace Task_Management.Domain.Entities;

public class TaskItem : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public PriorityLevel Priority { get; set; }
    public int Order { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }
    public TaskStatusLevel Status { get; set; } = TaskStatusLevel.ToDo;

    // Who created the task; only they may delete it. Null for old tasks whose
    // creator isn't known.
    public int? CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    // The due date each reminder was last sent for, so it goes once per due
    // date and again if the date is moved.
    public DateTime? DueSoonReminderSentFor { get; set; }
    public DateTime? OverdueReminderSentFor { get; set; }

    // Subtasks relationship
    public int? ParentTaskId { get; set; }
    public TaskItem? ParentTask { get; set; }
    public ICollection<TaskItem> SubTasks { get; set; } = new List<TaskItem>();

    // Navigation properties
    public ICollection<User> Assignees { get; set; } = new List<User>();
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<ChecklistItem> ChecklistItems { get; set; } = new List<ChecklistItem>();
    public ICollection<TaskActivity> Activities { get; set; } = new List<TaskActivity>();
}
