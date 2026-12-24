using System.ComponentModel.DataAnnotations;

namespace EkipGorevApi.Dtos;

public class SubTaskRequest
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    public string? Title { get; set; }
}