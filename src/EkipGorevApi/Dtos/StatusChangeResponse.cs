using EkipGorevApi.Models;

namespace EkipGorevApi.Dtos;

public record StatusChangeResponse(
    TaskItemStatus FromStatus,
    TaskItemStatus ToStatus,
    int ChangedByUserId,
    string ChangedByName,
    DateTime ChangedAt);