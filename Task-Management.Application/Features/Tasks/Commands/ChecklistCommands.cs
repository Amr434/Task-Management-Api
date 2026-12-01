using AutoMapper;
using MediatR;
using Task_Management.Application.Features.Comments;
using Task_Management.Application.Features.Tasks.DTOs;
using Task_Management.Domain.Entities;
using Task_Management.Domain.Enums;
using Task_Management.Domain.Interfaces;
using Task_Management.Domain.Shared;
using Task_Management.Domain.Specifications.Tasks;

namespace Task_Management.Application.Features.Tasks.Commands;

// A task's checklist: tick-box lines inside the task. Anyone who can open the
// task's project can read and edit it, the same rule as comments and attachments.
// Adding, ticking, unticking and deleting go into the task's history (but don't
// notify people, see TaskNotifications); renaming and reordering don't.

internal static class ChecklistRules
{
    public static readonly Error TaskNotFound = new("Task.NotFound", "Task not found or you don't have access to it.");
    public static readonly Error ItemNotFound = new("Checklist.NotFound", "Checklist item not found.");

    public static async Task<TaskItem?> LoadAccessibleTaskAsync(IUnitOfWork unitOfWork, int taskId, int userId)
    {
        var task = await unitOfWork.Repository<TaskItem>().GetByIdAsync(taskId);
        if (task is null || !await CommentAccess.CanAccessProject(unitOfWork, task.ProjectId, userId))
        {
            return null;
        }
        return task;
    }

    public static Result<string> CleanText(string? text)
    {
        var clean = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length == 0)
        {
            return Result.Failure<string>(new Error("Checklist.EmptyText", "Write something for the checklist item."));
        }
        if (clean.Length > ChecklistItemLimits.TextMaxLength)
        {
            return Result.Failure<string>(new Error("Checklist.TextTooLong",
                $"A checklist item can be at most {ChecklistItemLimits.TextMaxLength} characters."));
        }
        return Result.Success(clean);
    }

    public static async Task<IReadOnlyList<ChecklistItem>> ListAsync(IUnitOfWork unitOfWork, int taskId) =>
        await unitOfWork.Repository<ChecklistItem>().ListAsync(new ChecklistItemsByTaskSpecification(taskId));
}

// ---- Read ----

public record GetChecklistQuery(int TaskId, int UserId) : IRequest<Result<IEnumerable<ChecklistItemDto>>>;

public class GetChecklistQueryHandler : IRequestHandler<GetChecklistQuery, Result<IEnumerable<ChecklistItemDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetChecklistQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<IEnumerable<ChecklistItemDto>>> Handle(GetChecklistQuery request, CancellationToken cancellationToken)
    {
        if (await ChecklistRules.LoadAccessibleTaskAsync(_unitOfWork, request.TaskId, request.UserId) is null)
        {
            return Result.Failure<IEnumerable<ChecklistItemDto>>(ChecklistRules.TaskNotFound);
        }
        var items = await ChecklistRules.ListAsync(_unitOfWork, request.TaskId);
        return Result.Success(_mapper.Map<IEnumerable<ChecklistItemDto>>(items));
    }
}

// ---- Add ----

public record AddChecklistItemCommand(int TaskId, int UserId, string Text) : IRequest<Result<ChecklistItemDto>>;

public class AddChecklistItemCommandHandler : IRequestHandler<AddChecklistItemCommand, Result<ChecklistItemDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AddChecklistItemCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<ChecklistItemDto>> Handle(AddChecklistItemCommand request, CancellationToken cancellationToken)
    {
        var text = ChecklistRules.CleanText(request.Text);
        if (text.IsFailure) return Result.Failure<ChecklistItemDto>(text.Error);

        if (await ChecklistRules.LoadAccessibleTaskAsync(_unitOfWork, request.TaskId, request.UserId) is null)
        {
            return Result.Failure<ChecklistItemDto>(ChecklistRules.TaskNotFound);
        }

        var existing = await ChecklistRules.ListAsync(_unitOfWork, request.TaskId);
        if (existing.Count >= ChecklistItemLimits.MaxItemsPerTask)
        {
            return Result.Failure<ChecklistItemDto>(new Error("Checklist.Full",
                $"A task can have at most {ChecklistItemLimits.MaxItemsPerTask} checklist items."));
        }

        var item = new ChecklistItem
        {
            TaskItemId = request.TaskId,
            Text = text.Value,
            Order = existing.Count == 0 ? 0 : existing.Max(i => i.Order) + 1,
        };
        _unitOfWork.Repository<ChecklistItem>().Add(item);
        TaskHistory.Record(_unitOfWork, request.TaskId, request.UserId, TaskActivityType.ChecklistItemAdded,
            newValue: TaskHistory.Excerpt(item.Text));
        await _unitOfWork.CompleteAsync();

        return Result.Success(_mapper.Map<ChecklistItemDto>(item));
    }
}

// ---- Rename / tick / untick ----

public record UpdateChecklistItemCommand(int TaskId, int ItemId, int UserId, string? Text, bool? IsDone)
    : IRequest<Result<ChecklistItemDto>>;

public class UpdateChecklistItemCommandHandler : IRequestHandler<UpdateChecklistItemCommand, Result<ChecklistItemDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateChecklistItemCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<ChecklistItemDto>> Handle(UpdateChecklistItemCommand request, CancellationToken cancellationToken)
    {
        if (await ChecklistRules.LoadAccessibleTaskAsync(_unitOfWork, request.TaskId, request.UserId) is null)
        {
            return Result.Failure<ChecklistItemDto>(ChecklistRules.TaskNotFound);
        }

        var item = (await ChecklistRules.ListAsync(_unitOfWork, request.TaskId)).FirstOrDefault(i => i.Id == request.ItemId);
        if (item is null) return Result.Failure<ChecklistItemDto>(ChecklistRules.ItemNotFound);

        if (request.Text is not null)
        {
            var text = ChecklistRules.CleanText(request.Text);
            if (text.IsFailure) return Result.Failure<ChecklistItemDto>(text.Error);
            item.Text = text.Value;
        }

        if (request.IsDone is bool done && done != item.IsDone)
        {
            item.IsDone = done;
            item.CompletedById = done ? request.UserId : null;
            item.CompletedAtUtc = done ? DateTime.UtcNow : null;
            if (!done) item.CompletedBy = null;
            TaskHistory.Record(_unitOfWork, request.TaskId, request.UserId,
                done ? TaskActivityType.ChecklistItemCompleted : TaskActivityType.ChecklistItemReopened,
                newValue: TaskHistory.Excerpt(item.Text));
        }

        _unitOfWork.Repository<ChecklistItem>().Update(item);
        await _unitOfWork.CompleteAsync();

        // Reload so CompletedBy is filled in for the response.
        var saved = (await ChecklistRules.ListAsync(_unitOfWork, request.TaskId)).First(i => i.Id == item.Id);
        return Result.Success(_mapper.Map<ChecklistItemDto>(saved));
    }
}

// ---- Delete ----

public record DeleteChecklistItemCommand(int TaskId, int ItemId, int UserId) : IRequest<Result<bool>>;

public class DeleteChecklistItemCommandHandler : IRequestHandler<DeleteChecklistItemCommand, Result<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteChecklistItemCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> Handle(DeleteChecklistItemCommand request, CancellationToken cancellationToken)
    {
        if (await ChecklistRules.LoadAccessibleTaskAsync(_unitOfWork, request.TaskId, request.UserId) is null)
        {
            return Result.Failure<bool>(ChecklistRules.TaskNotFound);
        }

        var item = (await ChecklistRules.ListAsync(_unitOfWork, request.TaskId)).FirstOrDefault(i => i.Id == request.ItemId);
        if (item is null) return Result.Failure<bool>(ChecklistRules.ItemNotFound);

        _unitOfWork.Repository<ChecklistItem>().Delete(item);
        TaskHistory.Record(_unitOfWork, request.TaskId, request.UserId, TaskActivityType.ChecklistItemDeleted,
            oldValue: TaskHistory.Excerpt(item.Text));
        await _unitOfWork.CompleteAsync();

        return Result.Success(true);
    }
}

// ---- Reorder ----

public record ReorderChecklistCommand(int TaskId, int UserId, IReadOnlyList<int> ItemIds)
    : IRequest<Result<IEnumerable<ChecklistItemDto>>>;

public class ReorderChecklistCommandHandler : IRequestHandler<ReorderChecklistCommand, Result<IEnumerable<ChecklistItemDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ReorderChecklistCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<IEnumerable<ChecklistItemDto>>> Handle(ReorderChecklistCommand request, CancellationToken cancellationToken)
    {
        if (await ChecklistRules.LoadAccessibleTaskAsync(_unitOfWork, request.TaskId, request.UserId) is null)
        {
            return Result.Failure<IEnumerable<ChecklistItemDto>>(ChecklistRules.TaskNotFound);
        }

        var items = await ChecklistRules.ListAsync(_unitOfWork, request.TaskId);
        var ids = request.ItemIds ?? Array.Empty<int>();
        // The new order must list every item exactly once, so nothing is lost.
        if (ids.Count != items.Count || ids.Distinct().Count() != ids.Count || !items.All(i => ids.Contains(i.Id)))
        {
            return Result.Failure<IEnumerable<ChecklistItemDto>>(new Error("Checklist.BadOrder",
                "The checklist changed in the meantime. Reload the task and try again."));
        }

        var repo = _unitOfWork.Repository<ChecklistItem>();
        foreach (var item in items)
        {
            var position = ids.IndexOf(item.Id);
            if (item.Order != position)
            {
                item.Order = position;
                repo.Update(item);
            }
        }
        await _unitOfWork.CompleteAsync();

        return Result.Success(_mapper.Map<IEnumerable<ChecklistItemDto>>(items.OrderBy(i => i.Order)));
    }
}

internal static class ReadOnlyListExtensions
{
    public static int IndexOf(this IReadOnlyList<int> list, int value)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] == value) return i;
        }
        return -1;
    }
}
