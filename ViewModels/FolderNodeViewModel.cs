using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace RenPyTranslator.ViewModels;

public partial class FolderNodeViewModel : ObservableObject
{
    public string Name { get; }
    public ObservableCollection<object> Children { get; } = [];

    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    public FolderNodeViewModel(string name)
    {
        Name = name;
    }
}
