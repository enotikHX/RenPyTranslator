using Avalonia;
using Avalonia.Controls;
using RenPyTranslator.Core.Utilities;
using RenPyTranslator.Services;
using RenPyTranslator.ViewModels;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace RenPyTranslator.Views;

public partial class MainWindow : Window
{
    private bool _suppressSave;

    public MainWindow()
    {
        InitializeComponent();

        var vm = new MainViewModel();
        DataContext = vm;
        vm.Attach(this);
        vm.PropertyChanged += OnViewModelPropertyChanged;

        SyncRowHeights(vm);

        RestoreBounds();

        PositionChanged += (_, _) => TrackNormalBounds();
        SizeChanged += (_, _) => TrackNormalBounds();
        Closing += async (_, _) => await SaveBoundsAsync();
    }

    // Записывает геометрию только в Normal-состоянии и только если окно не закрывается
    private void TrackNormalBounds()
    {
        if (_suppressSave)
        {
            return;
        }

        if (WindowState == WindowState.Normal)
        {
            var s = AppSettings.Instance;
            s.WindowWidth = Width;
            s.WindowHeight = Height;
            s.WindowPositionX = Position.X;
            s.WindowPositionY = Position.Y;
            s.HasSavedWindowBounds = true;
        }
    }

    private void RestoreBounds()
    {
        var s = AppSettings.Instance;
        if (!s.HasSavedWindowBounds)
        {
            return;
        }

        var savedRect = new PixelRect(
            s.WindowPositionX,
            s.WindowPositionY,
            (int)s.WindowWidth,
            (int)s.WindowHeight
        );

        bool isVisibleOnAnyScreen = false;
        foreach (var screen in Screens.All)
        {
            // Оставляем запас минимум 50x50 пикселей, чтобы пользователь мог ухватиться за заголовок окна
            var intersection = screen.WorkingArea.Intersect(savedRect);

            if (intersection.Width >= 50 && intersection.Height >= 50)
            {
                isVisibleOnAnyScreen = true;
                break;
            }
        }

        if (!isVisibleOnAnyScreen)
        {
            // Если второй монитор отключили — открываем по центру основного экрана
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            return;
        }

        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = s.WindowWidth;
        Height = s.WindowHeight;
        Position = new PixelPoint(s.WindowPositionX, s.WindowPositionY);

        if (s.WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private async Task SaveBoundsAsync()
    {
        _suppressSave = true; // блокируем TrackNormalBounds во время закрытия

        var s = AppSettings.Instance;
        s.WindowState = WindowState == WindowState.Minimized
            ? WindowState.Normal
            : WindowState;

        await SettingsService.SaveAsync();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsDialoguesVisible)
            or nameof(MainViewModel.IsStringsVisible)
            or nameof(MainViewModel.ShowDialogues)
            or nameof(MainViewModel.ShowStrings))
        {
            SyncRowHeights((MainViewModel)DataContext!);
        }
    }

    private void SyncRowHeights(MainViewModel vm)
    {
        if (CenterGrid is null || CenterGrid.RowDefinitions.Count < 3)
        {
            return;
        }

        if (!vm.HasDialogues)
        {
            CenterGrid.RowDefinitions[0].Height = new GridLength(0);
        }
        else
        {
            CenterGrid.RowDefinitions[0].Height = vm.ShowDialogues
                ? new GridLength(1, GridUnitType.Star)
                : GridLength.Auto;
        }

        if (!vm.HasStrings)
        {
            CenterGrid.RowDefinitions[2].Height = new GridLength(0);
        }
        else
        {
            CenterGrid.RowDefinitions[2].Height = vm.ShowStrings
                ? new GridLength(1, GridUnitType.Star)
                : GridLength.Auto;
        }
    }
}
