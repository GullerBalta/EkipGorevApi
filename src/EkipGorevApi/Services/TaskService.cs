using EkipGorevApi.Data;
using EkipGorevApi.Dtos;
using EkipGorevApi.Errors;
using EkipGorevApi.Models;
using EkipGorevApi.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EkipGorevApi.Services;

public class TaskService(AppDbContext db, CurrentUser currentUser, TimeProvider timeProvider)
{
    private const int MaxActiveTasksPerUser = 3;

    public async Task<PagedResponse<TaskResponse>> ListAsync(TaskListQuery query)
    {
        var tasks = db.Tasks.AsNoTracking();

        if (query.Status is not null)
            tasks = tasks.Where(t => t.Status == query.Status);

        if (query.AssigneeId is not null)
            tasks = tasks.Where(t => t.AssigneeId == query.AssigneeId);

        var totalCount = await tasks.CountAsync();

        var items = await tasks
            .Include(t => t.Assignee)
            .Include(t => t.SubTasks)
            .OrderBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResponse<TaskResponse>(
            items.Select(TaskResponse.From).ToList(), query.Page, query.PageSize, totalCount);
    }

    public async Task<TaskResponse> GetAsync(int id)
    {
        return TaskResponse.From(await FindTaskAsync(id));
    }

    public async Task<TaskResponse> CreateAsync(TaskRequest request)
    {
        var task = new TaskItem
        {
            Title = request.Title!,
            Description = request.Description,
            Assignee = await FindAssigneeAsync(request.AssigneeId!.Value),
            Priority = request.Priority!.Value,
            DueDate = request.DueDate!.Value,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        return TaskResponse.From(task);
    }

    public async Task<TaskResponse> UpdateAsync(int id, TaskRequest request)
    {
        await using var transaction = await BeginWriteAsync();
        var task = await FindTaskAsync(id);
        var assignee = await FindAssigneeAsync(request.AssigneeId!.Value);

        // Aktif görev el değiştiriyorsa yeni kişinin sınırı da kontrol edilir.
        if (task.Status == TaskItemStatus.InProgress && task.AssigneeId != assignee.Id)
            await EnsureHasCapacityAsync(assignee);

        task.Title = request.Title!;
        task.Description = request.Description;
        task.Assignee = assignee;
        task.Priority = request.Priority!.Value;
        task.DueDate = request.DueDate!.Value;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return TaskResponse.From(task);
    }

    public async Task DeleteAsync(int id)
    {
        db.Tasks.Remove(await FindTaskAsync(id));
        await db.SaveChangesAsync();
    }

    public async Task<TaskResponse> ChangeStatusAsync(int id, TaskItemStatus newStatus)
    {
        await using var transaction = await BeginWriteAsync();
        var task = await FindTaskAsync(id);

        EnsureCanChangeStatus(task);
        EnsureNextStep(task, newStatus);

        if (newStatus == TaskItemStatus.InProgress)
            await EnsureHasCapacityAsync(task.Assignee);

        if (newStatus == TaskItemStatus.Done)
            EnsureSubTasksCompleted(task);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        task.StatusChanges.Add(new StatusChange
        {
            FromStatus = task.Status,
            ToStatus = newStatus,
            ChangedByUserId = currentUser.User.Id,
            ChangedAt = now
        });

        task.Status = newStatus;

        if (newStatus == TaskItemStatus.InProgress)
            task.StartedAt = now;
        else
            task.CompletedAt = now;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return TaskResponse.From(task);
    }

    public async Task<List<StatusChangeResponse>> GetHistoryAsync(int id)
    {
        await FindTaskAsync(id);

        return await db.StatusChanges
            .Where(c => c.TaskItemId == id)
            .OrderBy(c => c.Id)
            .Select(c => new StatusChangeResponse(
                c.FromStatus, c.ToStatus, c.ChangedByUserId, c.ChangedByUser.Name, c.ChangedAt))
            .ToListAsync();
    }

    public async Task<SubTaskResponse> AddSubTaskAsync(int taskId, SubTaskRequest request)
    {
        await using var transaction = await BeginWriteAsync();
        var task = await FindTaskAsync(taskId);

        // Aksi halde bitmiş bir görevin bitmemiş alt görevi olurdu.
        if (task.Status == TaskItemStatus.Done)
            throw new ApiException(StatusCodes.Status409Conflict,
                "Tamamlanmış göreve alt görev eklenemez.");

        var subTask = new SubTask { Title = request.Title! };
        task.SubTasks.Add(subTask);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return SubTaskResponse.From(subTask);
    }

    public async Task<SubTaskResponse> CompleteSubTaskAsync(int taskId, int subTaskId)
    {
        var task = await FindTaskAsync(taskId);

        var subTask = task.SubTasks.FirstOrDefault(s => s.Id == subTaskId)
            ?? throw new ApiException(StatusCodes.Status404NotFound,
                $"{taskId} numaralı görevde {subTaskId} numaralı alt görev bulunamadı.");

        subTask.IsCompleted = true;
        await db.SaveChangesAsync();

        return SubTaskResponse.From(subTask);
    }

    // Kuralı kontrol etmek ile kaydetmek arasına başka bir yazma isteği giremesin diye kullanılır.
    // SQLite'ta bu transaction yazma kilidini baştan alır (BEGIN IMMEDIATE), ikinci istek sırasını bekler.
    private Task<IDbContextTransaction> BeginWriteAsync()
    {
        return db.Database.BeginTransactionAsync();
    }

    private void EnsureCanChangeStatus(TaskItem task)
    {
        var user = currentUser.User;

        if (user.Role != UserRole.Admin && user.Id != task.AssigneeId)
            throw new ApiException(StatusCodes.Status403Forbidden,
                "Görevin durumunu yalnızca atanan kişi veya bir yönetici değiştirebilir.");
    }

    private static void EnsureNextStep(TaskItem task, TaskItemStatus newStatus)
    {
        if (newStatus != task.Status + 1)
            throw new ApiException(StatusCodes.Status409Conflict,
                $"Görev {task.Status} durumundan {newStatus} durumuna geçirilemez. " +
                "Durum yalnızca ToDo, InProgress, Done sırasıyla birer adım ilerler.");
    }

    private static void EnsureSubTasksCompleted(TaskItem task)
    {
        var remaining = task.SubTasks.Count(s => !s.IsCompleted);

        if (remaining > 0)
            throw new ApiException(StatusCodes.Status409Conflict,
                $"Görev tamamlanamaz: {remaining} alt görev henüz tamamlanmadı.");
    }

    private async Task EnsureHasCapacityAsync(User assignee)
    {
        var activeCount = await db.Tasks.CountAsync(
            t => t.AssigneeId == assignee.Id && t.Status == TaskItemStatus.InProgress);

        if (activeCount >= MaxActiveTasksPerUser)
            throw new ApiException(StatusCodes.Status409Conflict,
                $"{assignee.Name} aynı anda en fazla {MaxActiveTasksPerUser} aktif göreve sahip olabilir.");
    }

    private async Task<TaskItem> FindTaskAsync(int id)
    {
        return await db.Tasks
            .Include(t => t.Assignee)
            .Include(t => t.SubTasks)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new ApiException(StatusCodes.Status404NotFound, $"{id} numaralı görev bulunamadı.");
    }

    private async Task<User> FindAssigneeAsync(int userId)
    {
        return await db.Users.FindAsync(userId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest,
                $"Görev atanamadı: {userId} numaralı kullanıcı bulunamadı.");
    }
}