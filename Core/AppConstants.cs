using Avalonia.Platform.Storage;
using System.IO;
using System.Reflection;

namespace RenPyTranslator.Core;

public static class AppConstants
{
    public const string PublisherName = "enotikHX";
    public const string AppName = "RenPyTranslator";

    public const string ProjectFileExtension = "rtdb";
    public const int BatchRowLimit = 25_000;

    public static string ProgramVersion { get; } =
        Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
            ?? "0.1.1-alpha";

    public static FilePickerFileType ProjectFileDialogFilter { get; } = new("Файлы проекта (*.rtdb)")
    {
        Patterns = ["*.rtdb"]
    };

    public static EnumerationOptions RpyFileEnumerationOptions { get; } = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden
                         | FileAttributes.System
                         | FileAttributes.ReparsePoint
    };
}
