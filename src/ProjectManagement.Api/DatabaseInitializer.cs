using Microsoft.EntityFrameworkCore;
using ProjectManagement.Application;
using ProjectManagement.Domain;
using ProjectManagement.Infrastructure;
namespace ProjectManagement.Api;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin)) return;
    //    var admin = await db.Users.FirstOrDefaultAsync(u =>
    //u.Role == UserRole.Admin &&
    //u.Email == "admin@example.com" &&
    //!u.IsDeleted);

    //    if (admin != null)
    //    {
    //        var passwordService = scope.ServiceProvider
    //            .GetRequiredService<IPasswordService>();

    //        admin.PasswordHash = passwordService.Hash(
    //            admin, configuration["SeedAdmin:Password"]!);

    //        admin.SecurityStamp = Guid.NewGuid();

    //        await db.SaveChangesAsync();
    //        return;
    //    }

    //    if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
    //        return;
        var email = configuration["SeedAdmin:Email"]?.Trim();
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) || email.Length > 254 || password is null || password.Length is < 12 or > 128)
            throw new InvalidOperationException("Configure SeedAdmin:Email and SeedAdmin:Password (12–128 characters). See README.");
        var user = new AppUser { Name = "Local Administrator", Email = email, NormalizedEmail = email.ToUpperInvariant(), Role = UserRole.Admin };
        user.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordService>().Hash(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
}
