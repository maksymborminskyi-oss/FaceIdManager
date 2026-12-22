using FaceIdManager.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;
using FaceIdManager.Api.Entities.Buildings;

namespace FaceIdManager.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Face> Faces => Set<Face>();
    public DbSet<FaceEmbedding> FaceEmbeddings => Set<FaceEmbedding>();
    public DbSet<AccessPoint> AccessPoints => Set<AccessPoint>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<BuildingModel> BuildingModels => Set<BuildingModel>();
    public DbSet<AccessLogStatus> AccessLogStatuses => Set<AccessLogStatus>();
    public DbSet<AccessLog> AccessLogs => Set<AccessLog>();
    public DbSet<AccessPermission> AccessPermissions => Set<AccessPermission>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Department
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("department");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasMaxLength(150)
                .IsRequired();

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.Property(e => e.Description)
                .HasColumnName("description")
                .HasColumnType("text");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();
        });

        // Position
        modelBuilder.Entity<Position>(entity =>
        {
            entity.ToTable("position");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasMaxLength(150)
                .IsRequired();

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.Property(e => e.Description)
                .HasColumnName("description")
                .HasColumnType("text");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();
        });

        // AppUser
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("app_user");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.FirstName)
                .HasColumnName("first_name")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.LastName)
                .HasColumnName("last_name")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.MiddleName)
                .HasColumnName("middle_name")
                .HasMaxLength(100);

            entity.Property(e => e.Email)
                .HasColumnName("email")
                .HasMaxLength(255)
                .IsRequired();

            entity.HasIndex(e => e.Email)
                .IsUnique();

            entity.Property(e => e.DepartmentId)
                .HasColumnName("department_id");

            entity.Property(e => e.PositionId)
                .HasColumnName("position_id");

            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasOne(e => e.Department)
                .WithMany(e => e.Users)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Position)
                .WithMany(e => e.Users)
                .HasForeignKey(e => e.PositionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Role
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("role");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.Property(e => e.Description)
                .HasColumnName("description")
                .HasColumnType("text");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();
        });

        // Account
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("account");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.HasIndex(e => e.UserId)
                .IsUnique();

            entity.Property(e => e.RoleId)
                .HasColumnName("role_id")
                .IsRequired();

            entity.Property(e => e.Username)
                .HasColumnName("username")
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(e => e.Username)
                .IsUnique();

            entity.Property(e => e.PasswordHash)
                .HasColumnName("password_hash")
                .HasColumnType("text")
                .IsRequired();

            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasOne(e => e.User)
                .WithOne(e => e.Account)
                .HasForeignKey<Account>(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Role)
                .WithMany(e => e.Accounts)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Face
        modelBuilder.Entity<Face>(entity =>
        {
            entity.ToTable("face");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(e => e.PhotoPath)
                .HasColumnName("photo_path")
                .HasColumnType("text")
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasOne(e => e.User)
                .WithMany(e => e.Faces)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // FaceEmbedding
        modelBuilder.Entity<FaceEmbedding>(entity =>
        {
            entity.ToTable("face_embedding");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.FaceId)
                .HasColumnName("face_id")
                .IsRequired();

            entity.HasIndex(e => e.FaceId)
                .IsUnique();

            entity.Property(e => e.Embedding)
                .HasColumnName("embedding")
                .HasColumnType("vector(512)")
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasOne(e => e.Face)
                .WithOne(e => e.Embedding)
                .HasForeignKey<FaceEmbedding>(e => e.FaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Building
        modelBuilder.Entity<Building>(entity =>
        {
            entity.ToTable("building");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.Code)
                .HasColumnName("code")
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(e => e.Code)
                .IsUnique();

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(e => e.Location)
                .HasColumnName("location")
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();
        });

        // BuildingModel
        modelBuilder.Entity<BuildingModel>(entity =>
        {
            entity.ToTable("building_model");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.BuildingId)
                .HasColumnName("building_id")
                .IsRequired();

            entity.Property(e => e.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(e => e.FilePath)
                .HasColumnName("file_path")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(e => e.FileHash)
                .HasColumnName("file_hash")
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(e => e.UploadedAt)
                .HasColumnName("uploaded_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.HasOne(e => e.Building)
                .WithMany(e => e.Models)
                .HasForeignKey(e => e.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.BuildingId, e.FileHash });

            entity.HasIndex(e => e.BuildingId)
                .IsUnique()
                .HasFilter("\"is_active\" = TRUE");
        });

        // AccessPoint
        modelBuilder.Entity<AccessPoint>(entity =>
        {
            entity.ToTable("access_point");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.BuildingId)
                .HasColumnName("building_id");

            entity.Property(e => e.Code)
                .HasColumnName("code")
                .HasMaxLength(100);

            entity.Property(e => e.ModelNodeName)
                .HasColumnName("model_node_name")
                .HasMaxLength(255);

            entity.HasOne(e => e.Building)
                .WithMany(e => e.AccessPoints)
                .HasForeignKey(e => e.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasMaxLength(150)
                .IsRequired();

            entity.HasIndex(e => new { e.BuildingId, e.Name })
                .IsUnique();

            entity.HasIndex(e => new { e.BuildingId, e.Code })
                .IsUnique()
                .HasFilter("\"code\" IS NOT NULL");

            entity.Property(e => e.Location)
                .HasColumnName("location")
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(e => e.FloorNumber)
                .HasColumnName("floor_number")
                .HasDefaultValue(1)
                .IsRequired();

            entity.Property(e => e.PositionX)
                .HasColumnName("position_x")
                .HasDefaultValue(0f)
                .IsRequired();

            entity.Property(e => e.PositionZ)
                .HasColumnName("position_z")
                .HasDefaultValue(0f)
                .IsRequired();

            entity.Property(e => e.RotationY)
                .HasColumnName("rotation_y")
                .HasDefaultValue(0f)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasColumnName("description")
                .HasColumnType("text");

            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();
        });

        // AccessPermission
        modelBuilder.Entity<AccessPermission>(entity =>
        {
            entity.ToTable("access_permission");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(e => e.AccessPointId)
                .HasColumnName("access_point_id")
                .IsRequired();

            entity.Property(e => e.ValidFrom)
                .HasColumnName("valid_from")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(e => e.ValidUntil)
                .HasColumnName("valid_until")
                .HasColumnType("timestamp with time zone");

            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasIndex(e => new { e.UserId, e.AccessPointId })
                .IsUnique();

            entity.HasOne(e => e.User)
                .WithMany(e => e.AccessPermissions)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AccessPoint)
                .WithMany(e => e.AccessPermissions)
                .HasForeignKey(e => e.AccessPointId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // AccessLogStatus
        modelBuilder.Entity<AccessLogStatus>(entity =>
        {
            entity.ToTable("access_log_status");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.Property(e => e.Description)
                .HasColumnName("description")
                .HasColumnType("text");
        });

        modelBuilder.Entity<AccessLogStatus>().HasData(
            new AccessLogStatus
            {
                Id = 1,
                Name = "Confirmed",
                Description = "Особа ідентифікована, доступ підтверджений."
            },
            new AccessLogStatus
            {
                Id = 2,
                Name = "NotFound",
                Description = "Особа не знайдено у базі даних."
            },
            new AccessLogStatus
            {
                Id = 3,
                Name = "ScanFailed",
                Description = "Не вдалося виконати розпізнавання обличчя."
            },
            new AccessLogStatus
            {
                Id = 4,
                Name = "CameraUnavailable",
                Description = "Камера недоступна."
            },
            new AccessLogStatus
            {
                Id = 5,
                Name = "AccessDenied",
                Description = "Особа ідентифікована, але не має права доступу до цієї точки."
            }
        );

        // AccessLog
        modelBuilder.Entity<AccessLog>(entity =>
        {
            entity.ToTable("access_log");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.AccessPointId)
                .HasColumnName("access_point_id")
                .IsRequired();

            entity.Property(e => e.StatusId)
                .HasColumnName("status_id")
                .IsRequired();

            entity.Property(e => e.UserId)
                .HasColumnName("user_id");

            entity.Property(e => e.SimilarityScore)
                .HasColumnName("similarity_score")
                .HasColumnType("double precision");

            entity.Property(e => e.Timestamp)
                .HasColumnName("timestamp")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasOne(e => e.AccessPoint)
                .WithMany(e => e.AccessLogs)
                .HasForeignKey(e => e.AccessPointId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Status)
                .WithMany(e => e.AccessLogs)
                .HasForeignKey(e => e.StatusId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.User)
                .WithMany(e => e.AccessLogs)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Notification
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("notification");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .UseIdentityByDefaultColumn();

            entity.Property(e => e.AccountId)
                .HasColumnName("account_id")
                .IsRequired();

            entity.Property(e => e.RelatedUserId)
                .HasColumnName("related_user_id");

            entity.Property(e => e.Type)
                .HasColumnName("type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.Title)
                .HasColumnName("title")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Message)
                .HasColumnName("message")
                .HasColumnType("text")
                .IsRequired();

            entity.Property(e => e.IsRead)
                .HasColumnName("is_read")
                .HasDefaultValue(false)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasOne(e => e.Account)
                .WithMany()
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.RelatedUser)
                .WithMany()
                .HasForeignKey(e => e.RelatedUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => new { e.AccountId, e.IsRead, e.CreatedAt });
        });
    }
}
