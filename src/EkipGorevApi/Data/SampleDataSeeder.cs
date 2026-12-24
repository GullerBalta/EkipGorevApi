using EkipGorevApi.Models;

namespace EkipGorevApi.Data;

// Raporu büyük veriyle denemek için örnek görevler ekler. Var olan görevlere dokunmaz.
// 3 aktif görev sınırına bilerek uymaz.
public static class SampleDataSeeder
{
    private const int TaskCount = 10_000;

    // Can'a (4) görev verilmez, böylece raporda görevi olmayan kullanıcı da görülür.
    private static readonly int[] UserIds = [1, 2, 3];

    public static async Task SeedAsync(AppDbContext db, DateTime now)
    {
        var random = new Random(42); // Her çalıştırmada aynı dağılım oluşsun.

        for (var i = 1; i <= TaskCount; i++)
            db.Tasks.Add(CreateTask(i, now, random));

        await db.SaveChangesAsync();
        Console.WriteLine($"{TaskCount} örnek görev eklendi.");
    }

    private static TaskItem CreateTask(int number, DateTime now, Random random)
    {
        var createdAt = now.AddDays(-random.Next(1, 180));
        var userId = UserIds[random.Next(UserIds.Length)];

        var task = new TaskItem
        {
            Title = $"Örnek görev {number}",
            Description = "Rapor performansını ölçmek için oluşturulan örnek görev.",
            AssigneeId = userId,
            Priority = (TaskPriority)random.Next(3),
            DueDate = DateOnly.FromDateTime(createdAt).AddDays(random.Next(3, 60)),
            CreatedAt = createdAt
        };

        var roll = random.Next(100);
        if (roll < 65) // %60 Done, %5 InProgress, kalanı ToDo
            Advance(task, TaskItemStatus.InProgress, createdAt.AddHours(random.Next(1, 12)));
        if (roll < 60)
            Advance(task, TaskItemStatus.Done, task.StartedAt!.Value.AddHours(random.Next(1, 12)));

        return task;
    }

    private static void Advance(TaskItem task, TaskItemStatus newStatus, DateTime changedAt)
    {
        task.StatusChanges.Add(new StatusChange
        {
            FromStatus = task.Status,
            ToStatus = newStatus,
            ChangedByUserId = task.AssigneeId,
            ChangedAt = changedAt
        });

        task.Status = newStatus;

        if (newStatus == TaskItemStatus.InProgress)
            task.StartedAt = changedAt;
        else
            task.CompletedAt = changedAt;
    }
}