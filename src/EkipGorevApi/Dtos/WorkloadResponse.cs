namespace EkipGorevApi.Dtos;

// AverageCompletionHours: son 30 günde tamamlanan görev yoksa null döner.
public record WorkloadResponse(
    int UserId,
    string UserName,
    int OpenTaskCount,
    int OverdueTaskCount,
    double? AverageCompletionHours);