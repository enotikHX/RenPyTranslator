using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RenPyTranslator.Data.Entities.Project;
using RenPyTranslator.Data.Entities.Shared;

namespace RenPyTranslator.Data.Contexts;

public class ProjectDbContext : DbContext
{
    private readonly string _dbFilePath;

    public DbSet<ProjectInfoEntity> ProjectInfo => Set<ProjectInfoEntity>();
    public DbSet<ProjectFileEntity> ProjectFiles => Set<ProjectFileEntity>();
    public DbSet<SourceLineEntity> SourceLines => Set<SourceLineEntity>();
    public DbSet<TranslationEntryEntity> TranslationEntries => Set<TranslationEntryEntity>();
    public DbSet<DictionaryEntity> Dictionaries => Set<DictionaryEntity>();
    public DbSet<GlossaryTermEntity> GlossaryTerms => Set<GlossaryTermEntity>();
    public DbSet<GlossaryVariationEntity> GlossaryVariations => Set<GlossaryVariationEntity>();

    public ProjectDbContext(string dbFilePath)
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
        modelBuilder.Entity<ProjectFileEntity>(entity =>
        {
            entity.HasIndex(e => e.RelativePath).IsUnique();
        });

        modelBuilder.Entity<SourceLineEntity>(entity =>
        {
            entity.HasKey(e => new { e.FileId, e.LineNumber });

            entity.HasOne(e => e.File)
                  .WithMany(f => f.SourceLines)
                  .HasForeignKey(e => e.FileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TranslationEntryEntity>(entity =>
        {
            entity.HasKey(e => new { e.FileId, e.Language, e.LineId });

            entity.HasIndex(e => e.Language);
            entity.HasIndex(e => new { e.FileId, e.TargetLineNumber }).IsUnique();

            entity.HasOne(e => e.File)
                  .WithMany(f => f.TranslationEntries)
                  .HasForeignKey(e => e.FileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.ConfigureGlossaryTables(uniqueDictionaryName: false);
    }
}
