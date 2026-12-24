using Microsoft.EntityFrameworkCore;
using RenPyTranslator.Core;
using RenPyTranslator.Core.Parsing;
using RenPyTranslator.Data;
using RenPyTranslator.Data.Entities.Global;
using RenPyTranslator.Data.Entities.Project;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RenPyTranslator.Services;

public static class ProjectService
{
    public static async Task CreateProjectAsync(string projectName, string sourceFolder, string outputRtdbPath)
    {
        await using var projectDb = await DbContextFactory.CreateNewProjectDatabaseAsync(outputRtdbPath);
        projectDb.ChangeTracker.AutoDetectChangesEnabled = false;

        // Одна общая транзакция на весь импорт
        await using var transaction = await projectDb.Database.BeginTransactionAsync();

        projectDb.ProjectInfo.Add(new ProjectInfoEntity
        {
            Id = 1,
            Name = projectName,
            CreatedAt = DateTime.Now,
            ToolVersion = AppConstants.ProgramVersion
        });

        await projectDb.SaveChangesAsync();
        projectDb.ChangeTracker.Clear();

        var rpyFiles = Directory.EnumerateFiles(sourceFolder, "*.rpy", SearchOption.AllDirectories);
        int fileId = 1;
        int pendingRows = 0;

        foreach (var filePath in rpyFiles)
        {
            var parseResult = RenpyParser.ParseFile(filePath, skipFilesWithoutTranslations: true);
            if (parseResult is null)
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(sourceFolder, filePath).Replace('\\', '/');
            projectDb.ProjectFiles.Add(new ProjectFileEntity
            {
                Id = fileId,
                RelativePath = relativePath
            });

            foreach (var sourceLine in parseResult.SourceLines)
            {
                sourceLine.FileId = fileId;
            }

            foreach (var entry in parseResult.TranslationEntries)
            {
                entry.FileId = fileId;
            }

            projectDb.SourceLines.AddRange(parseResult.SourceLines);
            projectDb.TranslationEntries.AddRange(parseResult.TranslationEntries);

            pendingRows += parseResult.SourceLines.Count + parseResult.TranslationEntries.Count;
            fileId++;

            // Отправка строк в БД и очистка трекера
            if (pendingRows >= AppConstants.BatchRowLimit)
            {
                await projectDb.SaveChangesAsync();
                projectDb.ChangeTracker.Clear();
                pendingRows = 0;
            }
        }

        // Дописываем остаток
        if (pendingRows > 0)
        {
            await projectDb.SaveChangesAsync();
            projectDb.ChangeTracker.Clear();
        }

        await transaction.CommitAsync();
        projectDb.ChangeTracker.AutoDetectChangesEnabled = true;

        await using var globalDb = DbContextFactory.CreateGlobalContext();
        var existing = await globalDb.RecentProjects.FirstOrDefaultAsync(p => p.FilePath == outputRtdbPath);

        if (existing is not null)
        {
            existing.LastOpenedAt = DateTime.Now;
            existing.ProjectName = projectName;
        }
        else
        {
            globalDb.RecentProjects.Add(new RecentProjectEntity
            {
                ProjectName = projectName,
                FilePath = outputRtdbPath,
                LastOpenedAt = DateTime.Now
            });
        }
        await globalDb.SaveChangesAsync();
    }

    public static async Task<ProjectOpenResult> OpenProjectAsync(string rtdbPath)
    {
        await DbContextFactory.ValidateProjectDatabaseAsync(rtdbPath);

        await using var db = DbContextFactory.CreateProjectContext(rtdbPath);

        var info = await db.ProjectInfo.FirstAsync();
        var files = await db.ProjectFiles.ToListAsync();
        var languages = await db.TranslationEntries
            .Select(t => t.Language)
            .Distinct()
            .ToListAsync();

        return new ProjectOpenResult(info, files, languages);
    }

    public static async Task<List<TranslationEntryEntity>> GetFileEntriesAsync(string rtdbPath, int fileId, string language)
    {
        await using var db = DbContextFactory.CreateProjectContext(rtdbPath);

        return await db.TranslationEntries
            .Where(t => t.FileId == fileId && t.Language == language)
            .OrderBy(t => t.TargetLineNumber)
            .ToListAsync();
    }

    public static async Task SaveEntryAsync(string rtdbPath, TranslationEntryEntity entry)
    {
        await using var db = DbContextFactory.CreateProjectContext(rtdbPath);

        var existing = await db.TranslationEntries.FindAsync(entry.FileId, entry.Language, entry.LineId);
        if (existing is not null)
        {
            existing.TranslatedLine = entry.TranslatedLine;
            existing.HasValidationErrors = entry.HasValidationErrors;
            await db.SaveChangesAsync();
        }
    }
}