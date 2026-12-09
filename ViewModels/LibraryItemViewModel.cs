using SeriesWatcher.Models;

namespace SeriesWatcher.ViewModels;

public sealed class LibraryItemViewModel
{
    public LibraryItemViewModel(LibraryItem item, string? progressLabel = null)
    {
        Item = item;
        ProgressLabel = progressLabel ?? string.Empty;
    }

    public LibraryItem Item { get; }
    public string Title => Item.Title;
    public string FolderPath => Item.FolderPath;
    public string KindLabel => Item.Kind == LibraryKind.Series ? "Sorozat" : "Film";
    public string ProgressLabel { get; set; }
}
