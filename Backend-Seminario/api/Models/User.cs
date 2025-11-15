namespace RedDiff.Api.Models;

public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? NombreCompleto { get; set; }
    public bool Activo { get; set; } = true;
    public string Role { get; set; } = "User";
}

