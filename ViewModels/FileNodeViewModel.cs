namespace RenPyTranslator.ViewModels;

public class FileNodeViewModel
{
    public int FileId { get; }
    public string Name { get; }
    public string RelativePath { get; }

    public FileNodeViewModel(int fileId, string name, string relativePath)
    {
        FileId = fileId;
        Name = name;
        RelativePath = relativePath;
    }
}
