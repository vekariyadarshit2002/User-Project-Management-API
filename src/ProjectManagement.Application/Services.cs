using ProjectManagement.Domain;
namespace ProjectManagement.Application;

public sealed class AuthService(IUserRepository users, IPasswordService passwords, ITokenService tokens, IUnitOfWork work) : IAuthService
{
    public async Task<TokenDto> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim().ToUpperInvariant(), ct);
        if (user is null)
        {
            passwords.VerifyDummy(request.Password);
            throw new InvalidCredentialsException();
        }
        if (!passwords.Verify(user, request.Password, out var rehash)) throw new InvalidCredentialsException();
        if (rehash) { user.PasswordHash = passwords.Hash(user, request.Password); await work.SaveAsync(ct); }
        return tokens.Issue(user);
    }
}

public sealed class UserService(IUserRepository users, IPasswordService passwords, IUnitOfWork work) : IUserService
{
    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim(); var normalized = email.ToUpperInvariant();
        if (await users.EmailExistsAsync(normalized, null, ct)) throw new ConflictException("Email is already registered.");
        var user = new AppUser { Name = request.Name.Trim(), Email = email, NormalizedEmail = normalized, Role = request.Role };
        user.PasswordHash = passwords.Hash(user, request.Password);
        users.Add(user); await work.SaveAsync(ct);
        return Map(user);
    }
    public async Task<UserDto> UpdateAsync(int id, int actorId, UpdateUserRequest request, CancellationToken ct)
    {
        var user = await RequireAsync(id, true, ct);
        if (id == actorId && request.Role != UserRole.Admin) throw new ConflictException("You cannot remove your own Admin role.");
        var email = request.Email.Trim(); var normalized = email.ToUpperInvariant();
        if (await users.EmailExistsAsync(normalized, id, ct)) throw new ConflictException("Email is already registered.");
        user.Name = request.Name.Trim(); user.Email = email; user.NormalizedEmail = normalized;
        user.Role = request.Role!.Value;
        if (request.Password is not null) user.PasswordHash = passwords.Hash(user, request.Password);
        user.SecurityStamp = Guid.NewGuid(); // invalidate existing tokens on account changes
        await work.SaveAsync(ct); return Map(user);
    }
    public async Task DeleteAsync(int id, int actorId, CancellationToken ct)
    {
        if (id == actorId) throw new ConflictException("You cannot delete your own account.");
        var user = await RequireAsync(id, true, ct);
        user.IsDeleted = true; user.DeletedAtUtc = DateTime.UtcNow; user.SecurityStamp = Guid.NewGuid();
        await work.SaveAsync(ct);
    }
    public async Task<UserDto> GetAsync(int id, CancellationToken ct) => Map(await RequireAsync(id, false, ct));
    public Task<PageResult<UserDto>> ListAsync(UserQuery query, CancellationToken ct) => users.ListAsync(query, ct);
    private async Task<AppUser> RequireAsync(int id, bool tracked, CancellationToken ct) =>
        await users.FindAsync(id, tracked, ct) ?? throw new NotFoundException("User not found.");
    private static UserDto Map(AppUser user) => new(user.Id, user.Name, user.Email, user.Role, user.CreatedAtUtc);
}

public sealed class ProjectService(IProjectRepository projects, IUserRepository users, IUnitOfWork work) : IProjectService
{
    public async Task<ProjectDto> CreateAsync(SaveProjectRequest request, CancellationToken ct)
    {
        var project = new Project { Name = request.Name.Trim(), Description = request.Description?.Trim(), Status = request.Status };
        projects.Add(project); await work.SaveAsync(ct);
        return new(project.Id, project.Name, project.Description, project.Status, project.CreatedAtUtc, 0);
    }
    public async Task<ProjectDto> UpdateAsync(int id, SaveProjectRequest request, CancellationToken ct)
    {
        var project = await projects.FindAsync(id, ct) ?? throw new NotFoundException("Project not found.");
        project.Name = request.Name.Trim(); project.Description = request.Description?.Trim(); project.Status = request.Status;
        await work.SaveAsync(ct); return await GetAsync(id, null, ct);
    }
    public async Task<ProjectDto> GetAsync(int id, int? userId, CancellationToken ct) =>
        await projects.ReadAsync(id, userId, ct) ?? throw new NotFoundException("Project not found.");
    public Task<PageResult<ProjectDto>> ListAsync(ProjectQuery query, int? userId, CancellationToken ct) => projects.ListAsync(query, userId, ct);
    public async Task AssignAsync(int projectId, int userId, CancellationToken ct)
    {
        if (await projects.FindAsync(projectId, ct) is null) throw new NotFoundException("Project not found.");
        if (await users.FindAsync(userId, false, ct) is null) throw new NotFoundException("User not found.");
        if (await projects.HasAssignmentAsync(projectId, userId, ct)) return; // idempotent PUT
        projects.Assign(new ProjectUser { ProjectId = projectId, UserId = userId });
        await work.SaveAsync(ct);
    }
}
