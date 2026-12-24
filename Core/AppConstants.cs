using Avalonia.Platform.Storage;
using System.Reflection;

namespace RenPyTranslator.Core;

public static class AppConstants
{
    public static string ProgramVersion
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is not null
                ? $"{version.Major}.{version.Minor}.{version.Build}"
                : "0.1.0";
        }
    }

    // Расширение и фильтр для файлов БД проекта (*.rtdb)
    public const string ProjectFileExtension = "rtdb";

    public static FilePickerFileType ProjectFileDialogFilter { get; } = new("Файлы проекта (*.rtdb)")
    {
        Patterns = ["*.rtdb"]
    };

    // Ограничения производительности
    public const int BatchRowLimit = 25_000;
}
