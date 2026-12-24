using System.ComponentModel.DataAnnotations;
using EkipGorevApi.Models;

namespace EkipGorevApi.Dtos;

// Oluşturma ve güncelleme aynı alanları alır. Durum bilerek yoktur, kendi adresinden değişir.
// Alanlar nullable: gönderilmeyen alan varsayılan değere dönüşmek yerine 400 ile reddedilir.
public class TaskRequest
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    public string? Title { get; set; }

    [MaxLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Atanan kişi zorunludur.")]
    public int? AssigneeId { get; set; }

    [Required(ErrorMessage = "Öncelik zorunludur.")]
    public TaskPriority? Priority { get; set; }

    [Required(ErrorMessage = "Son tarih zorunludur.")]
    public DateOnly? DueDate { get; set; }
}