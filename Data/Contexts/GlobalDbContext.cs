using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RenPyTranslator.Data.Entities.Global;
using RenPyTranslator.Data.Entities.Shared;

namespace RenPyTranslator.Data.Contexts;

public class GlobalDbContext : DbContext
{
    private readonly string _dbFilePath;

    public DbSet<AppSettingEntity> AppSettings => Set<AppSettingEntity>();
    public DbSet<RecentProjectEntity> RecentProjects => Set<RecentProjectEntity>();
    public DbSet<DictionaryEntity> Dictionaries => Set<DictionaryEntity>();
    public DbSet<GlossaryTermEntity> GlossaryTerms => Set<GlossaryTermEntity>();
    public DbSet<GlossaryVariationEntity> GlossaryVariations => Set<GlossaryVariationEntity>();

    public GlobalDbContext(string dbFilePath)
    {
        _dbFilePath = dbFilePath;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _dbFilePath,
            ForeignKeys = true,
            Pooling = false
        }.ToString();

        optionsBuilder.UseSqlite(connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecentProjectEntity>(entity =>
        {
            entity.HasIndex(e => e.FilePath).IsUnique();
            entity.HasIndex(e => e.LastOpenedAt);
        });

        modelBuilder.ConfigureGlossaryTables(uniqueDictionaryName: true);
    }
}
