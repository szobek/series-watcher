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
        var item = new LibraryItem
        {
            Title = "raw",
            DisplayTitle = "Dark",
            FolderPath = @"D:\Series\Dark",
            Kind = LibraryKind.Series
        };

        var vm = new LibraryItemViewModel(item, "Hol tartasz: S01E01 · 12:34", LibraryStatus.InProgress, 0.4);
        vm.Title.Should().Be("Dark");
        vm.KindLabel.Should().Be("Sorozat");
        vm.StatusLabel.Should().Be("Folyamatban");
        vm.ProgressFraction.Should().BeApproximately(0.4, 0.001);
    }
}
