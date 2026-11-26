namespace ProjectManagement.Domain;

public enum UserRole { Admin = 1, User = 2 }
public enum ProjectStatus { Active = 1, OnHold = 2, Completed = 3 }

public sealed class AppUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAtUtc { get; set; }
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
    public ICollection<ProjectUser> Projects { get; set; } = new List<ProjectUser>();
}

public sealed class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ProjectUser> Users { get; set; } = new List<ProjectUser>();
}

public sealed class ProjectUser
{
    public int ProjectId { get; set; }
    public int UserId { get; set; }
    public Project Project { get; set; } = null!;
    public AppUser User { get; set; } = null!;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}
