namespace EkipGorevApi.Models;

public class SubTask
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public bool IsCompleted { get; set; }

    public int TaskItemId { get; set; }
}
