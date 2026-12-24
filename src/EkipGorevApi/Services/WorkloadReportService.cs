using EkipGorevApi.Data;
using EkipGorevApi.Dtos;
using EkipGorevApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Services;

public class WorkloadReportService(AppDbContext db, TimeProvider timeProvider)
{
    private const int CompletionWindowDays = 30;

    public async Task<List<WorkloadResponse>> GetAsync()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var completedSince = now.AddDays(-CompletionWindowDays);
        const int done = (int)TaskItemStatus.Done;

        // EF Core, SQLite'ta iki tarihin farkının ortalamasını SQL'e çeviremediği için sorgu elle yazıldı.
        // LEFT JOIN sayesinde hiç görevi olmayan kullanıcılar da raporda yer alır.
        return await db.Database.SqlQuery<WorkloadResponse>($"""
            SELECT u.Id AS UserId,
                   u.Name AS UserName,
                   COUNT(CASE WHEN t.Status <> {done} THEN 1 END) AS OpenTaskCount,
                   COUNT(CASE WHEN t.Status <> {done} AND t.DueDate < {today} THEN 1 END) AS OverdueTaskCount,
                   ROUND(AVG(CASE WHEN t.CompletedAt >= {completedSince}
                                  THEN (julianday(t.CompletedAt) - julianday(t.StartedAt)) * 24 END), 2)
                       AS AverageCompletionHours
            FROM Users u
            LEFT JOIN Tasks t ON t.AssigneeId = u.Id
            GROUP BY u.Id, u.Name
            ORDER BY u.Id
            """).ToListAsync();
    }
}