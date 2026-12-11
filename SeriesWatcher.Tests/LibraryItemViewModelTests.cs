using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.ViewModels;

namespace SeriesWatcher.Tests;

public class LibraryItemViewModelTests
{
    [Fact]
    public void Exposes_cleaned_title_and_status()
    {
        lock (LocalizationService.SyncRoot)
        {
            var previous = LocalizationService.Current.CurrentId;
            LocalizationService.Current.SetLanguage("en");
            try
            {
                var item = new LibraryItem
                {
                    Title = "raw",
                    DisplayTitle = "Dark",
                    FolderPath = @"D:\Series\Dark",
                    Kind = LibraryKind.Series
                };

                var vm = new LibraryItemViewModel(item, "Progress: S01E01 · 12:34", LibraryStatus.InProgress, 0.4);
                vm.Title.Should().Be("Dark");
                vm.KindLabel.Should().Be("Series");
                vm.StatusLabel.Should().Be("In progress");
                vm.ProgressFraction.Should().BeApproximately(0.4, 0.001);
            }
            finally
            {
                LocalizationService.Current.SetLanguage(previous);
            }
        }
    }

    [Fact]
    public void Title_uses_DisplayTitle_after_rename()
    {
        var item = new LibraryItem
        {
            Title = "Raw.Folder.Name.1080p",
            DisplayTitle = "Raw.Folder.Name.1080p",
            FolderPath = @"D:\Shows\Raw"
        };
        var vm = new LibraryItemViewModel(item, "Kezdés", LibraryStatus.New, 0);

        item.DisplayTitle = "Szép cím";

        vm.Title.Should().Be("Szép cím");
        item.EffectiveTitle.Should().Be("Szép cím");
    }
}
