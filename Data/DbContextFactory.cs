using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RenPyTranslator.Core;
using RenPyTranslator.Data.Contexts;
using RenPyTranslator.Data.Entities.Shared;
using System;
using System.IO;
using System.Threading.Tasks;

namespace RenPyTranslator.Data;

public static class DbContextFactory
{
    // ASCII-сигнатура "RTDB" (52/54/44/42) и версия схемы БД проекта
    public const int ProjectApplicationId = 0x52544442;
    public const int ProjectSchemaVersion = 1;

    public static string GlobalDbPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppConstants.PublisherName,
        AppConstants.AppName,
        "global.db"
    );

    public static GlobalDbContext CreateGlobalContext() => new(GlobalDbPath);

    public static ProjectDbContext CreateProjectContext(string projectDbPath) => new(projectDbPath);

    public static async Task InitializeGlobalDatabaseAsync()
    {
        string? dir = Path.GetDirectoryName(GlobalDbPath);

        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await using var db = CreateGlobalContext();
        await db.Database.EnsureCreatedAsync();
    }

    public static async Task<ProjectDbContext> CreateNewProjectDatabaseAsync(string projectDbPath)
    {
        if (File.Exists(projectDbPath))
        {
            SqliteConnection.ClearAllPools();
            File.Delete(projectDbPath);
        }

        string? dir = Path.GetDirectoryName(projectDbPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var db = CreateProjectContext(projectDbPath);
        await db.Database.EnsureCreatedAsync();

        await db.Database.ExecuteSqlRawAsync($"PRAGMA application_id = {ProjectApplicationId};");
        await db.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {ProjectSchemaVersion};");

        // Без файлов -wal и -shm и балансровка скорости записи
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = DELETE;");
        await db.Database.ExecuteSqlRawAsync("PRAGMA synchronous = NORMAL;");

        return db;
    }

    public static async Task ValidateProjectDatabaseAsync(string projectDbPath)
    {
        if (!File.Exists(projectDbPath))
        {
            throw new FileNotFoundException("Файл проекта не найден.", projectDbPath);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = projectDbPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA application_id;";
        int appId = Convert.ToInt32(await cmd.ExecuteScalarAsync());

        if (appId != ProjectApplicationId)
        {
            throw new InvalidDataException("Выбранный файл повреждён или не является проектом RenPyTranslator.");
        }

        cmd.CommandText = "PRAGMA user_version;";
        int version = Convert.ToInt32(await cmd.ExecuteScalarAsync());

        if (version > ProjectSchemaVersion)
        {
            throw new InvalidDataException($"Файл создан в более новой версии программы (версия схемы {version}).");
        }
    }

    internal static void ConfigureGlossaryTables(this ModelBuilder modelBuilder, bool uniqueDictionaryName)
    {
        modelBuilder.Entity<DictionaryEntity>(entity =>
        {
            if (uniqueDictionaryName)
            {
                entity.HasIndex(e => e.Name).IsUnique();
            }
        });

        modelBuilder.Entity<GlossaryTermEntity>(entity =>
        {
            entity.HasIndex(e => new { e.DictionaryId, e.SourceTerm }).IsUnique();

            entity.HasOne(e => e.Dictionary)
                  .WithMany(d => d.Terms)
                  .HasForeignKey(e => e.DictionaryId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GlossaryVariationEntity>(entity =>
        {
            entity.HasIndex(e => e.FormText);

            entity.HasOne(e => e.Term)
                  .WithMany(t => t.Variations)
                  .HasForeignKey(e => e.TermId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
