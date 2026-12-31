using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RenPyTranslator.Core;
using RenPyTranslator.Core.Models;
using RenPyTranslator.Core.Utilities;
using RenPyTranslator.Core.Validation;
using RenPyTranslator.Data.Entities.Project;
using RenPyTranslator.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RenPyTranslator.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private Window? _owner;
    private string? _currentRtdbPath;

    public ObservableCollection<object> RootItems { get; } = [];
    public ObservableCollection<string> AvailableLanguages { get; } = [];
    public ObservableCollection<EntryRowViewModel> DialogueEntries { get; } = [];
    public ObservableCollection<EntryRowViewModel> StringEntries { get; } = [];
    public ObservableCollection<ValidationIssue> ValidationIssues { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateProjectCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenProjectCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? ProjectName { get; set; }

    [ObservableProperty]
    public partial string? SelectedLanguage { get; set; }

    [ObservableProperty]
    public partial object? SelectedNode { get; set; }

    [ObservableProperty]
    public partial EntryRowViewModel? SelectedEntry { get; set; }

    [ObservableProperty]
    public partial string? EditorOriginalText { get; set; }

    [ObservableProperty]
    public partial string? EditorTranslatedText { get; set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDialoguesVisible))]
    public partial bool ShowDialogues { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDialoguesVisible))]
    public partial bool HasDialogues { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStringsVisible))]
    public partial bool ShowStrings { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStringsVisible))]
    public partial bool HasStrings { get; set; }

    public bool IsDialoguesVisible => HasDialogues && ShowDialogues;
    public bool IsStringsVisible => HasStrings && ShowStrings;
    public bool IsSplitterVisible => IsDialoguesVisible && IsStringsVisible;
    public bool HasMultipleLanguages => AvailableLanguages.Count > 1;
    public bool HasSelection => SelectedEntry is not null;
    public bool HasProject => _currentRtdbPath is not null;

    public void Attach(Window owner) => _owner = owner;

    private bool CanExecuteProjectAction() => !IsBusy;

    partial void OnSelectedLanguageChanged(string? value)
    {
        if (_currentRtdbPath is not null && SelectedNode is FileNodeViewModel file)
        {
            _ = LoadFileEntriesAsync(file);
        }
    }

    partial void OnSelectedNodeChanged(object? value)
    {
        if (value is FileNodeViewModel file)
        {
            _ = LoadFileEntriesAsync(file);
        }
    }

    partial void OnSelectedEntryChanged(EntryRowViewModel? value)
    {
        EditorOriginalText = value?.OriginalText;
        EditorTranslatedText = value?.TranslatedText;
        OnPropertyChanged(nameof(HasSelection));
        RunValidation();
    }

    partial void OnEditorTranslatedTextChanged(string? value) => RunValidation();

    private async Task LoadFileEntriesAsync(FileNodeViewModel file)
    {
        if (_currentRtdbPath is null || string.IsNullOrEmpty(SelectedLanguage))
        {
            return;
        }

        var entries = await ProjectService.GetFileEntriesAsync(_currentRtdbPath, file.FileId, SelectedLanguage);
        DialogueEntries.Clear();
        StringEntries.Clear();

        foreach (var e in entries)
        {
            var row = new EntryRowViewModel(e);
            if (row.IsInterface)
            {
                StringEntries.Add(row);
            }
            else
            {
                DialogueEntries.Add(row);
            }
        }

        HasDialogues = DialogueEntries.Count > 0;
        HasStrings = StringEntries.Count > 0;

        SelectedEntry = DialogueEntries.FirstOrDefault() ?? StringEntries.FirstOrDefault();
    }

    private void RunValidation()
    {
        ValidationIssues.Clear();
        if (SelectedEntry is null)
        {
            return;
        }

        var result = RenpySyntaxValidator.Validate(EditorTranslatedText, SelectedEntry.OriginalText);
        foreach (var issue in result.Issues)
        {
            ValidationIssues.Add(issue);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteProjectAction))]
    private async Task CreateProjectAsync()
    {
        if (_owner?.StorageProvider is not { } storage)
        {
            return;
        }

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Выберите папку с .rpy",
            AllowMultiple = false
        });

        if (folders.Count == 0)
        {
            return;
        }

        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить проект",
            SuggestedFileName = "project.rtdb",
            DefaultExtension = AppConstants.ProjectFileExtension,
            FileTypeChoices = [AppConstants.ProjectFileDialogFilter]
        });

        if (file is null)
        {
            return;
        }

        var rtdbPath = file.Path.LocalPath;
        var sourceFolder = folders[0].Path.LocalPath;
        var projectName = Path.GetFileNameWithoutExtension(rtdbPath);
        var progress = new Progress<string>(msg => StatusMessage = msg);

        try
        {
            IsBusy = true;
            StatusMessage = "Подготовка к импорту...";

            var sw = Stopwatch.StartNew();

            await Task.Run(() => ProjectService.CreateProjectAsync(
                projectName,
                sourceFolder,
                rtdbPath,
                progress));

            sw.Stop();

            await OpenProjectInternalAsync(rtdbPath, $"Проект создан за {sw.Elapsed.TotalSeconds:F2} сек.");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка создания проекта: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteProjectAction))]
    private async Task OpenProjectAsync()
    {
        if (_owner?.StorageProvider is not { } storage)
        {
            return;
        }

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Открыть проект",
            AllowMultiple = false,
            FileTypeFilter = [AppConstants.ProjectFileDialogFilter]
        });

        if (files.Count == 0)
        {
            return;
        }

        await OpenProjectInternalAsync(files[0].Path.LocalPath);
    }

    private async Task OpenProjectInternalAsync(string rtdbPath, string? resultStatus = null)
    {
        try
        {
            var result = await ProjectService.OpenProjectAsync(rtdbPath);
            _currentRtdbPath = rtdbPath;
            ProjectName = result.Info.Name;
            OnPropertyChanged(nameof(HasProject));

            AvailableLanguages.Clear();
            foreach (var lang in result.AvailableLanguages)
            {
                AvailableLanguages.Add(lang);
            }
            OnPropertyChanged(nameof(HasMultipleLanguages));

            RootItems.Clear();
            BuildFileTree(result.Files);

            foreach (var item in RootItems.OfType<FolderNodeViewModel>())
            {
                item.IsExpanded = true;
            }

            SelectedNode = FindFirstFile(RootItems);

            DialogueEntries.Clear();
            StringEntries.Clear();
            HasDialogues = HasStrings = false;
            SelectedEntry = null;
            SelectedLanguage = AvailableLanguages.FirstOrDefault();

            StatusMessage = resultStatus ?? $"Проект «{ProjectName}» загружен.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    private void BuildFileTree(List<ProjectFileEntity> files)
    {
        var folderMap = new Dictionary<string, FolderNodeViewModel>(StringComparer.OrdinalIgnoreCase);

        foreach (var f in files.OrderBy(x => x.RelativePath, new PathExplorerComparer()))
        {
            var segments = f.RelativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var children = RootItems;
            var pathAccum = string.Empty;

            for (int i = 0; i < segments.Length - 1; i++)
            {
                pathAccum = i == 0
                    ? segments[i]
                    : $"{pathAccum}/{segments[i]}";
                if (!folderMap.TryGetValue(pathAccum, out var folder))
                {
                    folder = new FolderNodeViewModel(segments[i]);
                    folderMap[pathAccum] = folder;
                    children.Add(folder);
                }
                children = folder.Children;
            }

            children.Add(new FileNodeViewModel(f.Id, segments[^1], f.RelativePath));
        }
    }

    private static FileNodeViewModel? FindFirstFile(IEnumerable<object> items)
    {
        foreach (var item in items)
        {
            if (item is FileNodeViewModel file)
            {
                return file;
            }

            if (item is FolderNodeViewModel folder)
            {

                var found = FindFirstFile(folder.Children);
                if (found is not null)
                {
                    return found;
                }
            }
        }
        return null;
    }

    [RelayCommand(CanExecute = nameof(CanExecuteProjectAction))]
    private async Task ExportAsync()
    {
        if (_currentRtdbPath is null || string.IsNullOrEmpty(SelectedLanguage))
        {
            StatusMessage = "Нет открытого проекта или выбранного языка.";
            return;
        }
        if (_owner?.StorageProvider is not { } storage)
        {
            return;
        }
        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Папка для экспорта перевода",
            AllowMultiple = false
        });
        if (folders.Count == 0)
        {
            return;
        }
        var rtdbPath = _currentRtdbPath;
        var exportFolder = folders[0].Path.LocalPath;
        var language = SelectedLanguage;
        try
        {
            IsBusy = true;
            StatusMessage = "Идёт экспорт файлов...";
            var sw = Stopwatch.StartNew();
            await Task.Run(() => RenpyExportService.ExportAsync(rtdbPath, exportFolder, language));
            sw.Stop();
            StatusMessage = $"Экспорт в «{exportFolder}» завершён за {sw.Elapsed.TotalSeconds:F2} сек.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка экспорта: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveEntryAsync()
    {
        if (SelectedEntry is null || _currentRtdbPath is null)
        {
            return;
        }

        var model = SelectedEntry.Model;
        var text = EditorTranslatedText ?? string.Empty;

        if (SelectedEntry.IsInterface)
        {
            var indent = OldNewPair.ExtractIndent(model.RawOriginalLine);

            var (_, commentNew) = OldNewPair.ParseLine(model.TranslatedLine);

            model.TranslatedLine = new OldNewPair {
                New = text,
                CommentNew = commentNew
            }.FormatNewLine(indent);
        }
        else if (DialogueLine.TryParse(model.RawOriginalLine, out var dialogue))
        {
            dialogue.Text = text;
            model.TranslatedLine = dialogue.ToString();
        }
        else
        {
            model.TranslatedLine = text;
        }

        model.HasValidationErrors = ValidationIssues.Any(i => i.Severity == ValidationSeverity.Error);
        SelectedEntry.TranslatedText = text;
        await ProjectService.SaveEntryAsync(_currentRtdbPath, model);
        StatusMessage = $"Строка {model.LineId} сохранена.";
    }

    [RelayCommand]
    private void PreviousEntry() => MoveEntry(-1);

    [RelayCommand]
    private void NextEntry() => MoveEntry(1);

    private void MoveEntry(int delta)
    {
        if (SelectedEntry is null)
        {
            return;
        }
        var list = DialogueEntries.Contains(SelectedEntry)
            ? DialogueEntries
            : StringEntries;
        var index = list.IndexOf(SelectedEntry) + delta;
        if (index >= 0 && index < list.Count)
        {
            SelectedEntry = list[index];
        }
    }

    [RelayCommand]
    private void Exit() => _owner?.Close();
}
