using EkipGorevApi.Models;

namespace EkipGorevApi.Dtos;

public record UserResponse(int Id, string Name, UserRole Role);
