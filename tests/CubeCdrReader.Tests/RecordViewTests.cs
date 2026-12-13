using System.Globalization;
using Xunit;

namespace CubeCdrReader.Tests;

public class RecordViewTests
{
    private static readonly List<string[]> Rows = LogReader.ReadFile(
        Path.Combine(AppContext.BaseDirectory, "samples", "sample-cdrs.csv")).Rows;

    private static RecordFilters? Build(out string? error, string? from = null, string? through = null,
        string? min = null, string? max = null, string? forwarded = null, params (Column, string?)[] text) =>
        RecordView.BuildFilters(from, through, min, max, text, forwarded, out error, CultureInfo.InvariantCulture);

    [Fact]
    public void SortsDurationsAsNumbers()
    {
        var sorted = RecordView.Sort(Rows, Column.Duration, descending: false);
        var values = sorted.Select(r => r[(int)Column.Duration])
            .Where(v => v.Length > 0).Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToList();
        Assert.Equal(values.OrderBy(v => v).ToList(), values);
    }

    [Fact]
    public void SortsSetupTimesNewestFirstWhenDescending()
    {
        var sorted = RecordView.Sort(Rows, Column.Setup, descending: true);
        var times = sorted.Select(r => Cdr.Timestamp(r[(int)Column.Setup])!.Value.Clock).ToList();
        Assert.Equal(times.OrderByDescending(t => t).ToList(), times);
    }

    [Fact]
    public void EmptyBoxesMeanNoFilter()
    {
        var filters = Build(out var error, forwarded: "Any", text: [(Column.Calling, "  "), (Column.Codec, null)]);
        Assert.Null(error);
        Assert.Equal(Rows.Count, Rows.Count(filters!.Matches));
    }

    [Fact]
    public void ADateAloneCoversTheWholeDay()
    {
        var filters = Build(out var error, from: "2026-11-17", through: "2026-11-17")!;
        Assert.Null(error);
        Assert.Equal(new DateTime(2026, 11, 17), filters.SetupFrom);
        Assert.Equal(new DateTime(2026, 11, 18).AddTicks(-1), filters.SetupThrough);
    }

    [Fact]
    public void AMinuteCoversTheWholeMinute()
    {
        var filters = Build(out _, through: "2026-11-17 09:05")!;
        Assert.Equal(new DateTime(2026, 11, 17, 9, 6, 0).AddTicks(-1), filters.SetupThrough);
    }

    [Fact]
    public void RejectsBadInput()
    {
        Assert.Null(Build(out var error, from: "yesterday"));
        Assert.NotNull(error);
        Assert.Null(Build(out _, from: "2026-11-18", through: "2026-11-17"));
        Assert.Null(Build(out _, min: "-1"));
        Assert.Null(Build(out _, min: "10", max: "5"));
        Assert.Null(Build(out _, min: "abc"));
    }

    [Fact]
    public void AddsTextAndForwardedFilters()
    {
        var filters = Build(out _, forwarded: "Yes", text: [(Column.Codec, " g711 ")])!;
        Assert.Equal(2, filters.Fields!.Length);
        Assert.Contains((Column.Codec, "g711"), filters.Fields);
        Assert.Contains((Column.Forwarded, "Yes"), filters.Fields);
    }

    [Fact]
    public void SummaryMentionsTheImportLimit()
    {
        var result = new ImportResult { Files = 3, Skipped = 1, Limited = true };
        Assert.Contains("250,000-record import limit", RecordView.Summary(0, result));
    }
}
