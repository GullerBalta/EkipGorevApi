namespace EkipGorevApi.Models;

public class StatusChange
{
    public int Id { get; set; }
    public TaskItemStatus FromStatus { get; set; }
    public TaskItemStatus ToStatus { get; set; }
    public DateTime ChangedAt { get; set; }

    public int ChangedByUserId { get; set; }
    public User ChangedByUser { get; set; } = null!;

    public int TaskItemId { get; set; }
}
