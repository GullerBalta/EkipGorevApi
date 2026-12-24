namespace EkipGorevApi.Models;

// Sayısal sıra önemlidir: durum her seferinde bir adım ilerler.
public enum TaskItemStatus
{
    ToDo = 0,
    InProgress = 1,
    Done = 2
}

public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2
}

public class TaskItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public TaskPriority Priority { get; set; }
    public DateOnly DueDate { get; set; }
    public TaskItemStatus Status { get; set; } = TaskItemStatus.ToDo;

    public int AssigneeId { get; set; }
    public User Assignee { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    // Durum geri alınamadığı için bu iki zaman en fazla birer kez yazılır.
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public List<SubTask> SubTasks { get; set; } = [];
    public List<StatusChange> StatusChanges { get; set; } = [];
}
