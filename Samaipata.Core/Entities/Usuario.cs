namespace Samaipata.Core.Entities;

public enum UserRole
{
    Viewer = 1,
    Editor = 2,
    SuperAdmin = 3,
    Moderador = 4,
    JefeTransito = 5
}

public class Usuario : BaseEntity
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public UserRole Rol { get; set; } = UserRole.Editor;
    public bool EsActivo { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}
