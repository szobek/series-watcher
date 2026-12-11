using SeriesWatcher.Models;
using SeriesWatcher.Services;

namespace SeriesWatcher.ViewModels;

public sealed class LibraryItemViewModel
{
    public LibraryItemViewModel(
        LibraryItem item,
        string progressLabel,
        LibraryStatus status,
        double progressFraction)
    {
        Item = item;
        ProgressLabel = progressLabel;
        Status = status;
        ProgressFraction = progressFraction;
    }

    public LibraryItem Item { get; }
    public string Title => Item.EffectiveTitle;
    public string FolderPath => Item.FolderPath;
    public string KindLabel => Item.Kind == LibraryKind.Series
        ? LocalizationService.Current.T("kind.series")
        : LocalizationService.Current.T("kind.movie");
    public string ProgressLabel { get; }
    public LibraryStatus Status { get; }
    public double ProgressFraction { get; }
    public string StatusLabel => Status switch
    {
        LibraryStatus.Watched => LocalizationService.Current.T("status.watched"),
        LibraryStatus.InProgress => LocalizationService.Current.T("status.in_progress"),
        _ => LocalizationService.Current.T("status.new")
    };
}
