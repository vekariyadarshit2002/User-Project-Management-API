using Microsoft.EntityFrameworkCore;
using ProjectManagement.Application;
using ProjectManagement.Domain;
namespace ProjectManagement.Infrastructure;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<AppUser?> FindByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, ct);
    public Task<AppUser?> FindAsync(int id, bool tracked, CancellationToken ct) =>
        (tracked ? db.Users.AsTracking() : db.Users.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> EmailExistsAsync(string normalizedEmail, int? exceptId, CancellationToken ct) =>
        db.Users.IgnoreQueryFilters().AnyAsync(x => x.NormalizedEmail == normalizedEmail && (!exceptId.HasValue || x.Id != exceptId.Value), ct);
    public void Add(AppUser user) => db.Users.Add(user);
    public async Task<PageResult<UserDto>> ListAsync(UserQuery query, CancellationToken ct)
    {
        var q = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            var normalized = search.ToUpperInvariant();
            q = q.Where(x => x.Name.Contains(search) || x.NormalizedEmail.Contains(normalized));
        }
        if (query.Role.HasValue) q = q.Where(x => x.Role == query.Role.Value);
        var count = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new UserDto(x.Id, x.Name, x.Email, x.Role, x.CreatedAtUtc)).ToListAsync(ct);
        return new(items, query.Page, query.PageSize, count);
    }
}

public sealed class ProjectRepository(AppDbContext db) : IProjectRepository
{
    public Task<Project?> FindAsync(int id, CancellationToken ct) => db.Projects.SingleOrDefaultAsync(x => x.Id == id, ct);
    private IQueryable<Project> Visible(int? userId)
    {
        var q = db.Projects.AsNoTracking();
        return userId.HasValue ? q.Where(p => p.Users.Any(a => a.UserId == userId.Value)) : q;
    }
    private static IQueryable<ProjectDto> ProjectToDto(IQueryable<Project> q) =>
        q.Select(p => new ProjectDto(p.Id, p.Name, p.Description, p.Status, p.CreatedAtUtc, p.Users.Count()));
    public Task<ProjectDto?> ReadAsync(int id, int? userId, CancellationToken ct) =>
        ProjectToDto(Visible(userId).Where(p => p.Id == id)).SingleOrDefaultAsync(ct);
    public async Task<PageResult<ProjectDto>> ListAsync(ProjectQuery query, int? userId, CancellationToken ct)
    {
        var q = Visible(userId);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var search = query.Search.Trim(); q = q.Where(p => p.Name.Contains(search)); }
        if (query.Status.HasValue) q = q.Where(p => p.Status == query.Status.Value);
        var count = await q.CountAsync(ct);
        var items = await ProjectToDto(q.OrderBy(p => p.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(ct);
        return new(items, query.Page, query.PageSize, count);
    }
    public Task<bool> HasAssignmentAsync(int projectId, int userId, CancellationToken ct) =>
        db.ProjectUsers.AnyAsync(x => x.ProjectId == projectId && x.UserId == userId, ct);
    public void Add(Project project) => db.Projects.Add(project);
    public void Assign(ProjectUser assignment) => db.ProjectUsers.Add(assignment);
}
