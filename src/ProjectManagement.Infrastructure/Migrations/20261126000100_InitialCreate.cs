using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
namespace ProjectManagement.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261126000100_InitialCreate")]
public sealed class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Users", table => new
        {
            Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
            NormalizedEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
            PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
            Role = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
            IsDeleted = table.Column<bool>(type: "bit", nullable: false),
            CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
            DeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
            SecurityStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Users", x => x.Id));
        migrationBuilder.CreateTable("Projects", table => new
        {
            Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
            Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
            Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
            CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Projects", x => x.Id));
        migrationBuilder.CreateTable("ProjectUsers", table => new
        {
            ProjectId = table.Column<int>(type: "int", nullable: false),
            UserId = table.Column<int>(type: "int", nullable: false),
            AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_ProjectUsers", x => new { x.ProjectId, x.UserId });
            table.ForeignKey("FK_ProjectUsers_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_ProjectUsers_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_Users_NormalizedEmail", "Users", "NormalizedEmail", unique: true);
        migrationBuilder.CreateIndex("IX_Users_IsDeleted_Role_Id", "Users", new[] { "IsDeleted", "Role", "Id" });
        migrationBuilder.CreateIndex("IX_Projects_Status_Id", "Projects", new[] { "Status", "Id" });
        migrationBuilder.CreateIndex("IX_ProjectUsers_UserId_ProjectId", "ProjectUsers", new[] { "UserId", "ProjectId" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("ProjectUsers");
        migrationBuilder.DropTable("Projects");
        migrationBuilder.DropTable("Users");
    }
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => InitialSchemaModel.Build(modelBuilder);
}

// Frozen relational model for this initial migration and its snapshot.
internal static class InitialSchemaModel
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.34").HasAnnotation("Relational:MaxIdentifierLength", 128);
        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);
        modelBuilder.Entity("ProjectManagement.Domain.AppUser", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int");
            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));
            b.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<string>("Email").IsRequired().HasMaxLength(254).HasColumnType("nvarchar(254)");
            b.Property<string>("NormalizedEmail").IsRequired().HasMaxLength(254).HasColumnType("nvarchar(254)");
            b.Property<string>("PasswordHash").IsRequired().HasMaxLength(512).HasColumnType("nvarchar(512)");
            b.Property<string>("Role").IsRequired().HasMaxLength(16).HasColumnType("nvarchar(16)");
            b.Property<bool>("IsDeleted").HasColumnType("bit");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2");
            b.Property<DateTime?>("DeletedAtUtc").HasColumnType("datetime2");
            b.Property<Guid>("SecurityStamp").IsConcurrencyToken().HasColumnType("uniqueidentifier");
            b.HasKey("Id"); b.HasIndex("NormalizedEmail").IsUnique(); b.HasIndex("IsDeleted", "Role", "Id"); b.ToTable("Users");
        });
        modelBuilder.Entity("ProjectManagement.Domain.Project", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int");
            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            b.Property<string>("Description").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            b.Property<string>("Status").IsRequired().HasMaxLength(16).HasColumnType("nvarchar(16)");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2");
            b.HasKey("Id"); b.HasIndex("Status", "Id"); b.ToTable("Projects");
        });
        modelBuilder.Entity("ProjectManagement.Domain.ProjectUser", b =>
        {
            b.Property<int>("ProjectId").HasColumnType("int"); b.Property<int>("UserId").HasColumnType("int");
            b.Property<DateTime>("AssignedAtUtc").HasColumnType("datetime2");
            b.HasKey("ProjectId", "UserId"); b.HasIndex("UserId", "ProjectId"); b.ToTable("ProjectUsers");
        });
        modelBuilder.Entity("ProjectManagement.Domain.ProjectUser", b =>
        {
            b.HasOne("ProjectManagement.Domain.Project", "Project").WithMany("Users").HasForeignKey("ProjectId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("ProjectManagement.Domain.AppUser", "User").WithMany("Projects").HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Project"); b.Navigation("User");
        });
        modelBuilder.Entity("ProjectManagement.Domain.Project", b => b.Navigation("Users"));
        modelBuilder.Entity("ProjectManagement.Domain.AppUser", b => b.Navigation("Projects"));
    }
}
