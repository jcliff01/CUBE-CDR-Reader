using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using CubeCdrReader;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(CubeCdrReader.UiTests.TestApp))]

namespace CubeCdrReader.UiTests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public class WindowTests
{
    private static string Sample => Path.Combine(AppContext.BaseDirectory, "samples", "sample-cdrs.csv");

    private static async Task<ReaderWindow> OpenSample()
    {
        var window = new ReaderWindow();
        window.Show();
        await window.OpenPath(Sample);
        return window;
    }

    [AvaloniaFact]
    public async Task LoadsTheSampleIntoTheTable()
    {
        var window = await OpenSample();
        Assert.Equal(48, window.VisibleRows.Count);
        Assert.Same(window.VisibleRows, window.RecordsGrid.ItemsSource);
        Assert.StartsWith("48 of 48 records", window.StatusText);
    }

    [AvaloniaFact]
    public async Task FiltersRows()
    {
        var window = await OpenSample();
        window.FilterBox(Column.Codec).Text = "g711";
        window.ApplyFilters();
        Assert.NotEmpty(window.VisibleRows);
        Assert.True(window.VisibleRows.Count < 48);
        Assert.All(window.VisibleRows, row => Assert.Contains("g711", row[(int)Column.Codec], StringComparison.OrdinalIgnoreCase));

        window.ClearFilters();
        Assert.Equal(48, window.VisibleRows.Count);
    }

    [AvaloniaFact]
    public async Task ShowsAMessageForBadFilters()
    {
        var window = await OpenSample();
        window.MinimumBox.Text = "-5";
        window.ApplyFilters();
        Assert.NotEqual("", window.FilterErrorText);
        Assert.Equal(48, window.VisibleRows.Count);
    }

    [AvaloniaFact]
    public async Task SortsByAColumnAndReverses()
    {
        var window = await OpenSample();
        window.SortBy((int)Column.Setup);
        var first = window.VisibleRows.Select(r => Cdr.Timestamp(r[(int)Column.Setup])!.Value.Clock).ToList();
        Assert.Equal(first.OrderBy(t => t).ToList(), first);
        Assert.EndsWith("▲", window.RecordsGrid.Columns[(int)Column.Setup].Header as string);

        window.SortBy((int)Column.Setup);
        var second = window.VisibleRows.Select(r => Cdr.Timestamp(r[(int)Column.Setup])!.Value.Clock).ToList();
        Assert.Equal(first.OrderByDescending(t => t).ToList(), second);
    }

    [AvaloniaFact]
    public async Task SelectedRowsComeBackInTableOrder()
    {
        var window = await OpenSample();
        window.RecordsGrid.SelectedItems.Add(window.VisibleRows[5]);
        window.RecordsGrid.SelectedItems.Add(window.VisibleRows[2]);
        var rows = window.SelectedRows();
        Assert.Equal(2, rows.Count);
        Assert.Same(window.VisibleRows[2], rows[0]);
        Assert.Same(window.VisibleRows[5], rows[1]);
    }

    [AvaloniaFact]
    public async Task ReportsAMissingPath()
    {
        var window = new ReaderWindow();
        window.Show();
        await window.OpenPath(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
        Assert.StartsWith("Not found:", window.StatusText);
    }
}
