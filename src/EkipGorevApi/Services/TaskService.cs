using EkipGorevApi.Data;
using EkipGorevApi.Dtos;
using EkipGorevApi.Errors;
using EkipGorevApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Services;

public class TaskService(AppDbContext db, TimeProvider timeProvider)
{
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
        var task = await FindTaskAsync(id);

        task.Title = request.Title!;
        task.Description = request.Description;
        task.Assignee = await FindAssigneeAsync(request.AssigneeId!.Value);
        task.Priority = request.Priority!.Value;
        task.DueDate = request.DueDate!.Value;

        await db.SaveChangesAsync();

        return TaskResponse.From(task);
    }

    public async Task DeleteAsync(int id)
    {
        db.Tasks.Remove(await FindTaskAsync(id));
        await db.SaveChangesAsync();
    }

    public async Task<SubTaskResponse> AddSubTaskAsync(int taskId, SubTaskRequest request)
    {
        var task = await FindTaskAsync(taskId);

        var subTask = new SubTask { Title = request.Title! };
        task.SubTasks.Add(subTask);
        await db.SaveChangesAsync();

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