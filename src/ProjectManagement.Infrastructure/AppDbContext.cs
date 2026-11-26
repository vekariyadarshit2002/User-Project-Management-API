using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using ProjectManagement.Application;
using ProjectManagement.Domain;
namespace ProjectManagement.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectUser> ProjectUsers => Set<ProjectUser>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        var u = model.Entity<AppUser>();
        u.ToTable("Users"); u.HasKey(x => x.Id);
        u.Property(x => x.Name).HasMaxLength(100).IsRequired();
        u.Property(x => x.Email).HasMaxLength(254).IsRequired();
        u.Property(x => x.NormalizedEmail).HasMaxLength(254).IsRequired();
        u.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        u.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
        u.HasIndex(x => x.NormalizedEmail).IsUnique();
        u.HasIndex(x => new { x.IsDeleted, x.Role, x.Id });
        u.HasQueryFilter(x => !x.IsDeleted);
        u.Property(x => x.SecurityStamp).IsConcurrencyToken();
        var p = model.Entity<Project>();
        p.ToTable("Projects"); p.HasKey(x => x.Id);
        p.Property(x => x.Name).HasMaxLength(150).IsRequired();
        p.Property(x => x.Description).HasMaxLength(2000);
        p.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        p.HasIndex(x => new { x.Status, x.Id });
        var a = model.Entity<ProjectUser>();
        a.ToTable("ProjectUsers"); a.HasKey(x => new { x.ProjectId, x.UserId });
        a.HasIndex(x => new { x.UserId, x.ProjectId });
        a.HasOne(x => x.Project).WithMany(x => x.Users).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        a.HasOne(x => x.User).WithMany(x => x.Projects).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        a.HasQueryFilter(x => !x.User.IsDeleted);
    }
    public async Task SaveAsync(CancellationToken ct)
    {
        try { await SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("The record was changed. Reload and retry."); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new ConflictException("A record with the same unique key already exists."); }
    }
}
