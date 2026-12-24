using EkipGorevApi.Models;

namespace EkipGorevApi.Dtos;

public record SubTaskResponse(int Id, string Title, bool IsCompleted)
{
    public static SubTaskResponse From(SubTask subTask) =>
        new(subTask.Id, subTask.Title, subTask.IsCompleted);
}

public record TaskResponse(
    int Id,
    string Title,
    string? Description,
    int AssigneeId,
    string AssigneeName,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    List<SubTaskResponse> SubTasks)
{
    public static TaskResponse From(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.AssigneeId,
        task.Assignee.Name,
        task.Priority,
        task.DueDate,
        task.Status,
        task.CreatedAt,
        task.StartedAt,
        task.CompletedAt,
        task.SubTasks.Select(SubTaskResponse.From).ToList());
}