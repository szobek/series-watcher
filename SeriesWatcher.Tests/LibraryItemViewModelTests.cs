using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.ViewModels;

namespace SeriesWatcher.Tests;

public class LibraryItemViewModelTests
{
    [Fact]
    public void Exposes_series_labels()
    {
        var item = new LibraryItem
        {
            Title = "Dark",
            FolderPath = @"D:\Series\Dark",
            Kind = LibraryKind.Series
        };

        var vm = new LibraryItemViewModel(item, "Hol tartasz: S01E01.mkv · 12:34");

        vm.Title.Should().Be("Dark");
        vm.FolderPath.Should().Be(@"D:\Series\Dark");
        vm.KindLabel.Should().Be("Sorozat");
        vm.ProgressLabel.Should().Be("Hol tartasz: S01E01.mkv · 12:34");
        vm.Item.Should().BeSameAs(item);
    }

    [Fact]
    public void Exposes_movie_label_and_default_progress()
    {
        var item = new LibraryItem
        {
            Title = "Dune",
            FolderPath = @"D:\Movies\Dune",
            Kind = LibraryKind.Movie
        };

        var vm = new LibraryItemViewModel(item);

        vm.KindLabel.Should().Be("Film");
        vm.ProgressLabel.Should().BeEmpty();
    }
}
