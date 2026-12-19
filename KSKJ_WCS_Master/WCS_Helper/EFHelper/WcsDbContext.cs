using Microsoft.EntityFrameworkCore;
using WCS_Common.Enums;
using WCS_Helper;
using WCS_Models.LoginViewModel;
using WCS_Models.PLCModel;
using WCS_Models.SqlModel;
using WCS_Models.WCSModel;
using WCS_Models.WCSModel.LogModel;

/// <summary>
/// WCS 统一数据库上下文（框架版）。
/// 通过 <see cref="DBType"/> 在 PostgreSQL / SQL Server / MySQL 之间切换；
/// 本文件只保留所有 WCS 项目都需要的通用表，具体项目的业务表请按下方注释追加 DbSet 与映射。
/// </summary>
public class WcsDbContext : DbContext
{
    // ===== 通用数据集：所有项目都保留 =====

    /// <summary>用户表（登录、角色）</summary>
    public DbSet<LoginSqlModel> Users { get; set; }

    /// <summary>日志表</summary>
    public DbSet<LogModel> Logs { get; set; }

    /// <summary>失败消息重发表（PLC 指令 / API 请求自动重发）</summary>
    public DbSet<RetryMessage> RetryMessages { get; set; }

    /// <summary>任务表（WMS 任务 ↔ TES 任务对应关系）</summary>
    public DbSet<TescorrespondsWms> TescorrespondsWms { get; set; }

    /// <summary>PLC 连接与数据块配置</summary>
    public DbSet<ConveInfo> ConveInfo { get; set; }

    /// <summary>PLC 待下发指令队列</summary>
    public DbSet<ConveSendMess> ConveSendMess { get; set; }

    // ===== 业务表扩展位置 =====
    // 新项目按现场表结构在此追加，例如：
    // public DbSet<Stationstatus> Stationstatus { get; set; }
    // public DbSet<Storagelocation> Storagelocations { get; set; }
    // 并在 OnModelCreating 中补对应 ToTable/HasKey 映射。

    /// <summary>当前使用的数据库类型（PostgreSQL / SqlServer / MySql），默认 MySql</summary>
    private DBType _dbType = DBType.MySql;

    /// <summary>当前生效的数据库连接字符串</summary>
    private string _connectionString = string.Empty;

    /// <summary>构造函数1（依赖注入用）：由 services.AddDbContext 传入 DbContextOptions 时使用。</summary>
    public WcsDbContext(DbContextOptions<WcsDbContext> options) : base(options) { }

    /// <summary>构造函数2（工厂用）：显式指定数据库类型与连接串，由 DbContextFactory.CreateContext 调用。</summary>
    public WcsDbContext(DBType? dbType, string connectionString)
    {
        _dbType = dbType ?? DBType.MySql;
        _connectionString = connectionString ?? string.Empty;
    }

    /// <summary>构造函数3（无参）：自动从 appsettings.json 读取数据库类型与连接串。</summary>
    public WcsDbContext()
    {
        _dbType = ConfigurationHelper.GetDBType();
        _connectionString = ConfigurationHelper.GetConnectionString();
    }

    /// <summary>数据库提供程序配置：仅在未被外部 DbContextOptions 配置时生效。</summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            switch (_dbType)
            {
                case DBType.SqlServer:
                    optionsBuilder.UseSqlServer(_connectionString);
                    break;

                case DBType.MySql:
                    // 固定按 MySQL 8.0 版本生成 SQL；需要自动探测可改为 ServerVersion.AutoDetect
                    optionsBuilder.UseMySql(_connectionString, new MySqlServerVersion(new Version(8, 0, 36)));
                    break;

                case DBType.PostgreSQL:
                default:
                    optionsBuilder.UseNpgsql(_connectionString);
                    break;
            }

            // SQL 明细与敏感参数只在开发环境输出，生产环境关闭
            if (string.Equals(System.Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", System.StringComparison.OrdinalIgnoreCase))
            {
                optionsBuilder.LogTo(Console.WriteLine)
                  .EnableSensitiveDataLogging();
            }
        }
    }

    /// <summary>模型映射：只配置通用表；业务表请在下方按现场库结构追加。</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TescorrespondsWms>(entity =>
        {
            entity.ToTable("tescorresponds_wms");
            entity.HasKey(e => e.id);
            entity.Property(e => e.id).UseIdentityColumn();
            entity.Property(e => e.WcsId).HasColumnName("wcs_id");
            entity.Property(e => e.TesTaskID).HasColumnName("tes_task_id");
            entity.Property(e => e.WmsTaskID).HasColumnName("wms_task_id");
            entity.Property(e => e.WmsTaskType).HasColumnName("wms_task_type");
            entity.Property(e => e.CurrentPosition).HasColumnName("current_position");
            entity.Property(e => e.Statu).HasColumnName("statu");
            entity.Property(e => e.CreationTime).HasColumnName("creation_time");
            entity.Property(e => e.CompletionTime).HasColumnName("completion_time");
            entity.Property(e => e.TargetLocation).HasColumnName("target_location");
            entity.Property(e => e.Podid).HasColumnName("pod_id");
        });

        modelBuilder.Entity<LogModel>(entity =>
        {
            entity.ToTable("logs");
            entity.HasKey(e => e.Id);
        });

        modelBuilder.Entity<LoginSqlModel>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.Id);
        });

        modelBuilder.Entity<ConveInfo>(entity =>
        {
            entity.ToTable("ConveInfo");
            entity.HasKey(e => e.DataGuid);
        });

        modelBuilder.Entity<ConveSendMess>(entity =>
        {
            entity.ToTable("ConveSendMess");
            entity.HasKey(e => e.DataGuid);
        });

        modelBuilder.Entity<RetryMessage>(entity =>
        {
            entity.ToTable("retry_messages");
            entity.HasKey(e => e.Id);
        });

        // ===== 业务表映射扩展位置 =====
        // modelBuilder.Entity<Stationstatus>(entity => { ... });
    }
}
