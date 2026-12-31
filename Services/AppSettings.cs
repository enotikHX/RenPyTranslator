using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RenPyTranslator.Services;

public partial class AppSettings : ObservableObject
{
    public static AppSettings Instance { get; } = new();

    // Геометрия окна
    [ObservableProperty]
    public partial double WindowWidth { get; set; } = 1000;

    [ObservableProperty]
    public partial double WindowHeight { get; set; } = 600;

    [ObservableProperty]
    public partial int WindowPositionX { get; set; } = 100;

    [ObservableProperty]
    public partial int WindowPositionY { get; set; } = 100;

    [ObservableProperty]
    public partial WindowState WindowState { get; set; } = WindowState.Normal;

    [ObservableProperty]
    public partial bool HasSavedWindowBounds { get; set; } = false;

    // Парсер и интерфейс
    [ObservableProperty]
    public partial bool MultiThreadParsing { get; set; } = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorFontFamily))]
    public partial string EditorFontFamilyName { get; set; } = "Consolas";

    public FontFamily EditorFontFamily => new(EditorFontFamilyName);

    [ObservableProperty]
    public partial double EditorFontSize { get; set; } = 14;

    [ObservableProperty]
    public partial bool EditorShowSpaces { get; set; } = true;

    [ObservableProperty]
    public partial bool EditorShowTabs { get; set; } = true;
}
