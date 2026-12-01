using Task_Management.Application.Features.Users.DTOs;

namespace Task_Management.Application.Features.Tasks.DTOs;

public class ChecklistItemDto
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public int Order { get; set; }
    public UserDto? CompletedBy { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public class CreateChecklistItemDto
{
    public string Text { get; set; } = string.Empty;
}

// Either or both may be sent; a missing field stays as it is.
public class UpdateChecklistItemDto
{
    public string? Text { get; set; }
    public bool? IsDone { get; set; }
}

// Every item id of the task, in the new order.
public class ReorderChecklistDto
{
    public List<int> ItemIds { get; set; } = new();
}
