using System.ComponentModel.DataAnnotations;
using EkipGorevApi.Models;

namespace EkipGorevApi.Dtos;

public class TaskListQuery
{
    public TaskItemStatus? Status { get; set; }

    public int? AssigneeId { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Sayfa numarası 1 veya daha büyük olmalıdır.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Sayfa boyutu 1 ile 100 arasında olmalıdır.")]
    public int PageSize { get; set; } = 20;
}