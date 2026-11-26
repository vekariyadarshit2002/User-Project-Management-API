using System.ComponentModel.DataAnnotations;
using ProjectManagement.Domain;

namespace ProjectManagement.Application;

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(128)] public string Password { get; set; } = "";
}
public sealed class CreateUserRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; set; } = "";
    [EnumDataType(typeof(UserRole))] public UserRole Role { get; set; } = UserRole.User;
}
public sealed class UpdateUserRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [StringLength(128, MinimumLength = 12)] public string? Password { get; set; }
    [Required, EnumDataType(typeof(UserRole))] public UserRole? Role { get; set; }
}
public sealed class SaveProjectRequest
{
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(2000)] public string? Description { get; set; }
    [EnumDataType(typeof(ProjectStatus))] public ProjectStatus Status { get; set; } = ProjectStatus.Active;
}
public class PageQuery
{
    [Range(1, 100000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
    [StringLength(100)] public string? Search { get; set; }
}
public sealed class UserQuery : PageQuery
{
    [EnumDataType(typeof(UserRole))] public UserRole? Role { get; set; }
}
public sealed class ProjectQuery : PageQuery
{
    [EnumDataType(typeof(ProjectStatus))] public ProjectStatus? Status { get; set; }
}
public sealed record UserDto(int Id, string Name, string Email, UserRole Role, DateTime CreatedAtUtc);
public sealed record ProjectDto(int Id, string Name, string? Description, ProjectStatus Status, DateTime CreatedAtUtc, int AssignedUserCount);
public sealed record TokenDto(string AccessToken, DateTime ExpiresAtUtc, string TokenType, UserRole Role);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
