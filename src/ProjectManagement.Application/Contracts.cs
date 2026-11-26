using ProjectManagement.Domain;
namespace ProjectManagement.Application;

public interface IUserRepository
{
    Task<AppUser?> FindByEmailAsync(string normalizedEmail, CancellationToken ct);
    Task<AppUser?> FindAsync(int id, bool tracked, CancellationToken ct);
    Task<bool> EmailExistsAsync(string normalizedEmail, int? exceptId, CancellationToken ct);
    Task<PageResult<UserDto>> ListAsync(UserQuery query, CancellationToken ct);
    void Add(AppUser user);
}
public interface IProjectRepository
{
    Task<Project?> FindAsync(int id, CancellationToken ct);
    Task<ProjectDto?> ReadAsync(int id, int? userId, CancellationToken ct);
    Task<PageResult<ProjectDto>> ListAsync(ProjectQuery query, int? userId, CancellationToken ct);
    Task<bool> HasAssignmentAsync(int projectId, int userId, CancellationToken ct);
    void Add(Project project);
    void Assign(ProjectUser assignment);
}
public interface IUnitOfWork { Task SaveAsync(CancellationToken ct); }
public interface IPasswordService
{
    string Hash(AppUser user, string password);
    bool Verify(AppUser user, string password, out bool needsRehash);
    void VerifyDummy(string password);
}
public interface ITokenService { TokenDto Issue(AppUser user); }
public interface IAuthService { Task<TokenDto> LoginAsync(LoginRequest request, CancellationToken ct); }
public interface IUserService
{
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<UserDto> UpdateAsync(int id, int actorId, UpdateUserRequest request, CancellationToken ct);
    Task DeleteAsync(int id, int actorId, CancellationToken ct);
    Task<UserDto> GetAsync(int id, CancellationToken ct);
    Task<PageResult<UserDto>> ListAsync(UserQuery query, CancellationToken ct);
}
public interface IProjectService
{
    Task<ProjectDto> CreateAsync(SaveProjectRequest request, CancellationToken ct);
    Task<ProjectDto> UpdateAsync(int id, SaveProjectRequest request, CancellationToken ct);
    Task<ProjectDto> GetAsync(int id, int? userId, CancellationToken ct);
    Task<PageResult<ProjectDto>> ListAsync(ProjectQuery query, int? userId, CancellationToken ct);
    Task AssignAsync(int projectId, int userId, CancellationToken ct);
}
public abstract class AppException(string message) : Exception(message) { }
public sealed class NotFoundException(string message) : AppException(message) { }
public sealed class ConflictException(string message) : AppException(message) { }
public sealed class InvalidCredentialsException() : AppException("Invalid email or password.") { }
