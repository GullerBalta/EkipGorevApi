using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EkipGorevApi.Dtos;
using EkipGorevApi.Models;
using Xunit;

namespace EkipGorevApi.Tests;

public class TaskRulesTests : IDisposable
{
    private const int Ayse = 1; // yönetici
    private const int Mehmet = 2;
    private const int Zeynep = 3;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public TaskRulesTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    // Kural 1: durum birer adım ilerler, geri dönmez.

    [Fact]
    public async Task Task_cannot_skip_from_ToDo_to_Done()
    {
        var taskId = await CreateTaskAsync(Mehmet);

        var response = await ChangeStatusAsync(Mehmet, taskId, TaskItemStatus.Done);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Done_task_cannot_move_back()
    {
        var taskId = await CreateStartedTaskAsync(Mehmet);
        var done = await ChangeStatusAsync(Mehmet, taskId, TaskItemStatus.Done);

        var response = await ChangeStatusAsync(Mehmet, taskId, TaskItemStatus.InProgress);

        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // Kural 2: tamamlanmamış alt görevi olan görev Done yapılamaz.

    [Fact]
    public async Task Task_with_incomplete_subtask_cannot_be_done()
    {
        var taskId = await CreateStartedTaskAsync(Mehmet);
        var first = await AddSubTaskAsync(taskId);
        var second = await AddSubTaskAsync(taskId);
        var third = await AddSubTaskAsync(taskId);

        await CompleteSubTaskAsync(taskId, first);
        await CompleteSubTaskAsync(taskId, second);
        var withTwoOfThree = await ChangeStatusAsync(Mehmet, taskId, TaskItemStatus.Done);

        await CompleteSubTaskAsync(taskId, third);
        var withAll = await ChangeStatusAsync(Mehmet, taskId, TaskItemStatus.Done);

        Assert.Equal(HttpStatusCode.Conflict, withTwoOfThree.StatusCode);
        Assert.Equal(HttpStatusCode.OK, withAll.StatusCode);
    }

    // Kural 3: bir kullanıcının en fazla 3 aktif görevi olabilir.

    [Fact]
    public async Task Fourth_active_task_cannot_be_started_even_by_admin()
    {
        for (var i = 0; i < 3; i++)
            await CreateStartedTaskAsync(Mehmet);
        var fourth = await CreateTaskAsync(Mehmet);

        var byMehmet = await ChangeStatusAsync(Mehmet, fourth, TaskItemStatus.InProgress);
        var byAdmin = await ChangeStatusAsync(Ayse, fourth, TaskItemStatus.InProgress);

        Assert.Equal(HttpStatusCode.Conflict, byMehmet.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, byAdmin.StatusCode);
    }

    [Fact]
    public async Task Active_task_cannot_be_reassigned_to_user_at_limit()
    {
        for (var i = 0; i < 3; i++)
            await CreateStartedTaskAsync(Mehmet);
        var zeynepsTask = await CreateStartedTaskAsync(Zeynep);

        var response = await SendAsync(
            Zeynep, HttpMethod.Put, $"/api/tasks/{zeynepsTask}", NewTask(Mehmet));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_starts_cannot_exceed_active_task_limit()
    {
        await CreateStartedTaskAsync(Mehmet);
        await CreateStartedTaskAsync(Mehmet);

        var waitingTasks = new List<int>();
        for (var i = 0; i < 10; i++)
            waitingTasks.Add(await CreateTaskAsync(Mehmet));

        // Mehmet ve Ayşe, kalan tek yer için aynı anda farklı görevleri başlatır.
        var responses = await Task.WhenAll(waitingTasks.Select((taskId, i) => Task.Run(
            () => ChangeStatusAsync(i % 2 == 0 ? Mehmet : Ayse, taskId, TaskItemStatus.InProgress))));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    // Kural 4: durumu yalnızca atanan kişi veya bir yönetici değiştirebilir.

    [Fact]
    public async Task Only_assignee_or_admin_can_change_status()
    {
        var taskId = await CreateTaskAsync(Mehmet);

        var byZeynep = await ChangeStatusAsync(Zeynep, taskId, TaskItemStatus.InProgress);
        var byAdmin = await ChangeStatusAsync(Ayse, taskId, TaskItemStatus.InProgress);

        Assert.Equal(HttpStatusCode.Forbidden, byZeynep.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
    }

    // Kural 5: gerçekleşen her durum değişikliği kaydedilir.

    [Fact]
    public async Task History_records_only_successful_changes()
    {
        var taskId = await CreateTaskAsync(Mehmet);
        await ChangeStatusAsync(Zeynep, taskId, TaskItemStatus.InProgress); // reddedilir
        await ChangeStatusAsync(Mehmet, taskId, TaskItemStatus.InProgress);
        await ChangeStatusAsync(Ayse, taskId, TaskItemStatus.Done);

        var response = await SendAsync(Zeynep, HttpMethod.Get, $"/api/tasks/{taskId}/history");
        var history = await ReadAsync<List<StatusChangeResponse>>(response);

        Assert.Collection(history,
            change =>
            {
                Assert.Equal(TaskItemStatus.ToDo, change.FromStatus);
                Assert.Equal(TaskItemStatus.InProgress, change.ToStatus);
                Assert.Equal(Mehmet, change.ChangedByUserId);
            },
            change =>
            {
                Assert.Equal(TaskItemStatus.InProgress, change.FromStatus);
                Assert.Equal(TaskItemStatus.Done, change.ToStatus);
                Assert.Equal(Ayse, change.ChangedByUserId);
            });
    }

    // Kullanıcı tanıma: Accept başlığı ne olursa olsun reddin nedeni dönmelidir.

    [Theory]
    [InlineData("")] // başlık hiç gönderilmez
    [InlineData("99")]
    public async Task Request_without_known_user_is_rejected_with_reason(string userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Add("Accept", "text/plain");
        if (userId != "")
            request.Headers.Add("X-User-Id", userId);

        var response = await _client.SendAsync(request);
        var error = await ReadAsync<JsonElement>(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEmpty(error.GetProperty("detail").GetString()!);
    }

    private static object NewTask(int assigneeId) => new
    {
        title = "Test görevi",
        assigneeId,
        priority = "Medium",
        dueDate = "2030-01-01"
    };

    private async Task<int> CreateTaskAsync(int assigneeId)
    {
        var response = await SendAsync(Ayse, HttpMethod.Post, "/api/tasks", NewTask(assigneeId));
        response.EnsureSuccessStatusCode();
        return (await ReadAsync<TaskResponse>(response)).Id;
    }

    private async Task<int> CreateStartedTaskAsync(int assigneeId)
    {
        var taskId = await CreateTaskAsync(assigneeId);
        var response = await ChangeStatusAsync(assigneeId, taskId, TaskItemStatus.InProgress);
        response.EnsureSuccessStatusCode();
        return taskId;
    }

    private Task<HttpResponseMessage> ChangeStatusAsync(int userId, int taskId, TaskItemStatus status)
    {
        return SendAsync(userId, HttpMethod.Post, $"/api/tasks/{taskId}/status", new { status });
    }

    private async Task<int> AddSubTaskAsync(int taskId)
    {
        var response = await SendAsync(
            Mehmet, HttpMethod.Post, $"/api/tasks/{taskId}/subtasks", new { title = "Alt görev" });
        response.EnsureSuccessStatusCode();
        return (await ReadAsync<SubTaskResponse>(response)).Id;
    }

    private async Task CompleteSubTaskAsync(int taskId, int subTaskId)
    {
        var response = await SendAsync(
            Mehmet, HttpMethod.Post, $"/api/tasks/{taskId}/subtasks/{subTaskId}/complete");
        response.EnsureSuccessStatusCode();
    }

    private Task<HttpResponseMessage> SendAsync(
        int userId, HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-User-Id", userId.ToString());
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        return _client.SendAsync(request);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        return (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;
    }
}