using EkipGorevApi.Dtos;
using EkipGorevApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorevApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(WorkloadReportService reportService) : ControllerBase
{
    [HttpGet("workload")]
    public Task<List<WorkloadResponse>> GetWorkload()
    {
        return reportService.GetAsync();
    }
}