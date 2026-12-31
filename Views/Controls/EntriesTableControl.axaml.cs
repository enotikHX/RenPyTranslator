using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using RenPyTranslator.ViewModels;
using System.Collections;

namespace RenPyTranslator.Views.Controls;

public partial class EntriesTableControl : UserControl
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<EntriesTableControl, string>(
            nameof(Title),
            string.Empty);

    public static readonly StyledProperty<bool> IsTableVisibleProperty =
        AvaloniaProperty.Register<EntriesTableControl, bool>(
            nameof(IsTableVisible),
            true,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<EntriesTableControl, IEnumerable?>(
            nameof(ItemsSource));

    public static readonly StyledProperty<EntryRowViewModel?> SelectedItemProperty =
        AvaloniaProperty.Register<EntriesTableControl, EntryRowViewModel?>(
            nameof(SelectedItem),
            defaultBindingMode: BindingMode.TwoWay);

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool IsTableVisible
    {
        get => GetValue(IsTableVisibleProperty);
        set => SetValue(IsTableVisibleProperty, value);
    }

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public EntryRowViewModel? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public EntriesTableControl()
    {
        InitializeComponent();
    }
}
