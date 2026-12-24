using EkipGorevApi.Dtos;
using EkipGorevApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorevApi.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController(TaskService taskService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<TaskResponse>> List([FromQuery] TaskListQuery query)
    {
        return taskService.ListAsync(query);
    }

    [HttpGet("{id:int}")]
    public Task<TaskResponse> Get(int id)
    {
        return taskService.GetAsync(id);
    }

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(TaskRequest request)
    {
        var task = await taskService.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public Task<TaskResponse> Update(int id, TaskRequest request)
    {
        return taskService.UpdateAsync(id, request);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await taskService.DeleteAsync(id);
        return NoContent();
    }

    [HttpPost("{id:int}/status")]
    public Task<TaskResponse> ChangeStatus(int id, ChangeStatusRequest request)
    {
        return taskService.ChangeStatusAsync(id, request.Status!.Value);
    }

    [HttpGet("{id:int}/history")]
    public Task<List<StatusChangeResponse>> GetHistory(int id)
    {
        return taskService.GetHistoryAsync(id);
    }

    [HttpPost("{id:int}/subtasks")]
    public async Task<ActionResult<SubTaskResponse>> AddSubTask(int id, SubTaskRequest request)
    {
        var subTask = await taskService.AddSubTaskAsync(id, request);
        return CreatedAtAction(nameof(Get), new { id }, subTask);
    }

    [HttpPost("{id:int}/subtasks/{subTaskId:int}/complete")]
    public Task<SubTaskResponse> CompleteSubTask(int id, int subTaskId)
    {
        return taskService.CompleteSubTaskAsync(id, subTaskId);
    }
}