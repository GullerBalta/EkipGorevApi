using System.ComponentModel.DataAnnotations;
using EkipGorevApi.Models;

namespace EkipGorevApi.Dtos;

public class ChangeStatusRequest
{
    [Required(ErrorMessage = "Yeni durum zorunludur.")]
    public TaskItemStatus? Status { get; set; }
}