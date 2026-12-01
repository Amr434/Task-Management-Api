using Task_Management.Domain.Enums;

namespace Task_Management.Application.Features.Tasks.DTOs;

public class TaskItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public PriorityLevel Priority { get; set; }
    public int Order { get; set; }
    public int ProjectId { get; set; }
    public TaskStatusLevel Status { get; set; }
    public int? ParentTaskId { get; set; }

    // Only this user may delete the task (clients use it to hide Delete).
    public int? CreatedById { get; set; }

    // Checklist progress for the "2/5" badge on cards (0/0 = no checklist).
    public int ChecklistTotal { get; set; }
    public int ChecklistDone { get; set; }

    // Additional properties for display in global views (like My Tasks)
    public string? ProjectName { get; set; }
    public string? SpaceName { get; set; }

    public ICollection<Task_Management.Application.Features.Tags.DTOs.TagDto> Tags { get; set; } = new List<Task_Management.Application.Features.Tags.DTOs.TagDto>();

    public ICollection<Task_Management.Application.Features.Users.DTOs.UserDto> Assignees { get; set; } = new List<Task_Management.Application.Features.Users.DTOs.UserDto>();
}
