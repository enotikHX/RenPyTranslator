using CommunityToolkit.Mvvm.ComponentModel;
using RenPyTranslator.Core.Models;
using RenPyTranslator.Data.Entities.Project;

namespace RenPyTranslator.ViewModels;

public partial class EntryRowViewModel : ObservableObject
{
    public TranslationEntryEntity Model { get; }
    public bool IsInterface => Model.IsInterfaceString;
    public string LineId => Model.LineId;
    public string OriginalText { get; }

    [ObservableProperty]
    public partial string? TranslatedText { get; set; }

    public EntryRowViewModel(TranslationEntryEntity model)
    {
        Model = model;
        OriginalText = ExtractText(model.RawOriginalLine, model.IsInterfaceString);
        TranslatedText = model.TranslatedLine is null
            ? null
            : ExtractText(model.TranslatedLine, model.IsInterfaceString);
    }

    private static string ExtractText(string line, bool isInterface)
    {
        if (isInterface)
        {
            return OldNewPair.ParseLine(line).Text;
        }

        return DialogueLine.TryParse(line, out var parsed)
            ? parsed.Text ?? line
            : line;
    }
}