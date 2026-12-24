namespace EkipGorevApi.Models;

public enum UserRole
{
    Member = 0,
    Admin = 1
}

public class User
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public UserRole Role { get; set; }
}
