using System.Net.Http.Json;
using EkipGorevApi.Data;
using EkipGorevApi.Dtos;
using EkipGorevApi.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EkipGorevApi.Tests;

public class WorkloadReportTests : IDisposable
{
    private const int Mehmet = 2;
    private const int Can = 4;

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;
    private readonly DateTime _now = DateTime.UtcNow;

    public WorkloadReportTests()
    {
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Add("X-User-Id", "1");
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    [Fact]
    public async Task Report_calculates_each_users_workload()
    {
        // Geçmiş tarihli görevler API'den oluşturulamadığı için veritabanına doğrudan eklenir.
        await AddTasksAsync(
            NewTask(TaskItemStatus.ToDo, dueInDays: -5),
            NewTask(TaskItemStatus.InProgress, dueInDays: 5),
            NewDoneTask(dueInDays: -5, completedDaysAgo: 1, hours: 10),
            NewDoneTask(dueInDays: -5, completedDaysAgo: 2, hours: 20),
            NewDoneTask(dueInDays: -5, completedDaysAgo: 40, hours: 100)); // 30 günden eski

        var report = await _client.GetFromJsonAsync<List<WorkloadResponse>>("/api/reports/workload");

        Assert.Equal(4, report!.Count);
        Assert.Equal(new WorkloadResponse(Mehmet, "Mehmet", 2, 1, 15), report.Single(r => r.UserId == Mehmet));
        Assert.Equal(new WorkloadResponse(Can, "Can", 0, 0, null), report.Single(r => r.UserId == Can));
    }

    private async Task AddTasksAsync(params TaskItem[] tasks)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync();
    }

    private TaskItem NewTask(TaskItemStatus status, int dueInDays) => new()
    {
        Title = "Test görevi",
        AssigneeId = Mehmet,
        Status = status,
        DueDate = DateOnly.FromDateTime(_now).AddDays(dueInDays),
        CreatedAt = _now.AddDays(-60)
    };

    private TaskItem NewDoneTask(int dueInDays, int completedDaysAgo, int hours)
    {
        var task = NewTask(TaskItemStatus.Done, dueInDays);
        task.CompletedAt = _now.AddDays(-completedDaysAgo);
        task.StartedAt = task.CompletedAt.Value.AddHours(-hours);
        return task;
    }
}