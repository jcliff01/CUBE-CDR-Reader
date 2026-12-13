using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace CubeCdrReader;

/// <summary>The main window: open logs, filter, sort, copy and export records.</summary>
internal sealed class ReaderWindow : Window
{
    private static readonly IReadOnlyList<string> ColumnTitles = CsvExport.ColumnTitles;
    private static readonly string AppTitle = "CUBE CDR Reader " +
        (typeof(ReaderWindow).Assembly.GetName().Version?.ToString(3) ?? "");

    private readonly TextBox start = Box(RecordView.TimeHint);
    private readonly TextBox end = Box(RecordView.TimeHint);
    private readonly TextBox minimum = Box("seconds");
    private readonly TextBox maximum = Box("seconds");
    private readonly Dictionary<Column, TextBox> fields = new();
    private readonly ComboBox forwarded = new()
    {
        ItemsSource = RecordView.ForwardedChoices, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch
    };
    private readonly Button openFile = new() { Content = "Open log file…" };
    private readonly Button openFolder = new() { Content = "Open folder…" };
    private readonly Button export = new() { Content = "Export to CSV…", IsEnabled = false };
    private readonly TextBlock filterError = new() { Foreground = Brushes.Firebrick, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock status = new()
    {
        Text = "Open a Cisco CUBE accounting log or folder, or drag one onto this window.",
        Margin = new Thickness(0, 8, 0, 0)
    };
    private readonly DataGrid grid = new()
    {
        IsReadOnly = true,
        SelectionMode = DataGridSelectionMode.Extended,
        CanUserSortColumns = true,
        CanUserResizeColumns = true,
        CanUserReorderColumns = true,
        GridLinesVisibility = DataGridGridLinesVisibility.All,
        HeadersVisibility = DataGridHeadersVisibility.Column,
        BorderThickness = new Thickness(1),
        BorderBrush = Brushes.LightGray
    };

    private ImportResult? imported;
    private List<string[]> visible = [];
    private Dictionary<string[], int> positions = new(ReferenceEqualityComparer.Instance);
    private RecordFilters applied = new();
    private int sortColumn = -1;
    private bool descending;
    private bool loading;

    internal ReaderWindow(string? startPath = null)
    {
        Title = AppTitle;
        Width = 1200;
        Height = 720;
        MinWidth = 860;
        MinHeight = 460;

        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(12) };
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        toolbar.Children.AddRange([openFile, openFolder, export]);
        layout.Children.Add(toolbar);
        var filters = BuildFilters();
        Grid.SetRow(filters, 1);
        layout.Children.Add(filters);
        Grid.SetRow(grid, 2);
        layout.Children.Add(grid);
        Grid.SetRow(status, 3);
        layout.Children.Add(status);
        Content = layout;

        for (int index = 0; index < ColumnTitles.Count; index++)
        {
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = ColumnTitles[index],
                Binding = new Binding($"[{index}]"),
                Width = new DataGridLength(ColumnTitles[index].EndsWith("time", StringComparison.Ordinal) ? 245 : 140)
            });
        }
        grid.Sorting += (_, args) =>
        {
            // Sort with the library's rules (times and durations by value), not as plain text.
            args.Handled = true;
            SortBy(grid.Columns.IndexOf(args.Column));
        };
        grid.AddHandler(KeyDownEvent, OnGridKey, RoutingStrategies.Tunnel);
        var copyItem = new MenuItem { Header = "Copy selected rows" };
        var exportItem = new MenuItem { Header = "Export shown rows to CSV…" };
        copyItem.Click += async (_, _) => await CopySelection();
        exportItem.Click += async (_, _) => await ExportRows();
        grid.ContextMenu = new ContextMenu { ItemsSource = new[] { copyItem, exportItem } };

        openFile.Click += async (_, _) => await OpenFile();
        openFolder.Click += async (_, _) => await OpenFolder();
        export.Click += async (_, _) => await ExportRows();

        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, args) =>
            args.DragEffects = !loading && args.Data.Contains(DataFormats.Files) ? DragDropEffects.Copy : DragDropEffects.None);
        AddHandler(DragDrop.DropEvent, async (_, args) =>
        {
            if (!loading && args.Data.GetFiles()?.FirstOrDefault()?.TryGetLocalPath() is { } path)
                await OpenPath(path);
        });

        if (startPath is not null)
            Opened += async (_, _) => await OpenPath(startPath);
    }

    // ---------- for the UI tests ----------
    internal IReadOnlyList<string[]> VisibleRows => visible;
    internal string StatusText => status.Text ?? "";
    internal string FilterErrorText => filterError.Text ?? "";
    internal TextBox FilterBox(Column column) => fields[column];
    internal TextBox SetupFromBox => start;
    internal TextBox MinimumBox => minimum;
    internal ComboBox ForwardedBox => forwarded;
    internal DataGrid RecordsGrid => grid;

    private static TextBox Box(string hint) => new() { Watermark = hint };

    private Control BuildFilters()
    {
        var panel = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), Margin = new Thickness(0, 0, 0, 10) };
        for (int row = 0; row < 7; row++)
            panel.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        void Add(int index, string name, Control input)
        {
            var label = new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 8, 2) };
            AutomationPropertiesHelper.SetName(input, name);
            input.Margin = new Thickness(0, 0, 8, 0);
            input.HorizontalAlignment = HorizontalAlignment.Stretch;
            Grid.SetColumn(label, index % 4);
            Grid.SetRow(label, index / 4 * 2);
            Grid.SetColumn(input, index % 4);
            Grid.SetRow(input, index / 4 * 2 + 1);
            panel.Children.Add(label);
            panel.Children.Add(input);
            if (input is TextBox box)
                box.KeyDown += (_, args) => { if (args.Key == Key.Enter) { ApplyFilters(); args.Handled = true; } };
        }

        Add(0, "Setup from", start);
        Add(1, "Setup through", end);
        Add(2, "Minimum duration (s)", minimum);
        Add(3, "Maximum duration (s)", maximum);
        for (int index = 0; index < RecordView.TextFilterColumns.Count; index++)
        {
            Column column = RecordView.TextFilterColumns[index];
            var input = new TextBox();
            fields.Add(column, input);
            Add(index + 4, ColumnTitles[(int)column], input);
        }
        Add(11, "Forwarded", forwarded);

        var apply = new Button { Content = "Apply filters", Classes = { "accent" } };
        var clear = new Button { Content = "Clear filters" };
        apply.Click += (_, _) => ApplyFilters();
        clear.Click += (_, _) => ClearFilters();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.AddRange([apply, clear, filterError]);
        Grid.SetRow(buttons, 6);
        Grid.SetColumnSpan(buttons, 4);
        panel.Children.Add(buttons);
        return panel;
    }

    internal void ApplyFilters()
    {
        var filters = RecordView.BuildFilters(start.Text, end.Text, minimum.Text, maximum.Text,
            fields.Select(field => (field.Key, field.Value.Text)), forwarded.SelectedItem as string, out string? error);
        filterError.Text = error ?? "";
        if (filters is null)
            return;
        applied = filters;
        RefreshRows();
    }

    internal void ClearFilters()
    {
        start.Text = end.Text = minimum.Text = maximum.Text = "";
        foreach (TextBox input in fields.Values)
            input.Text = "";
        forwarded.SelectedIndex = 0;
        ApplyFilters();
    }

    internal void SortBy(int column)
    {
        if (column < 0)
            return;
        descending = column == sortColumn && !descending;
        sortColumn = column;
        for (int index = 0; index < grid.Columns.Count; index++)
            grid.Columns[index].Header = ColumnTitles[index] + (index == column ? (descending ? "  ▼" : "  ▲") : "");
        RefreshRows();
    }

    internal async Task OpenPath(string path)
    {
        if (Directory.Exists(path))
            await LoadLogs(() => LogReader.ReadFolder(path));
        else if (File.Exists(path))
            await LoadLogs(() => LogReader.ReadFile(path));
        else
            ShowStatus("Not found: " + path, error: true);
    }

    private async Task OpenFile()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open a Cisco CUBE accounting log", AllowMultiple = false
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
            await LoadLogs(() => LogReader.ReadFile(path));
    }

    private async Task OpenFolder()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Open a folder of CUBE accounting logs", AllowMultiple = false
        });
        if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path)
            await LoadLogs(() => LogReader.ReadFolder(path));
    }

    private async Task LoadLogs(Func<ImportResult> read)
    {
        loading = true;
        openFile.IsEnabled = openFolder.IsEnabled = export.IsEnabled = false;
        ShowStatus("Reading CUBE accounting records…");
        try
        {
            imported = await Task.Run(read);
        }
        catch (Exception error)
        {
            // Anything unexpected is reported instead of closing the program.
            ShowStatus("Couldn't read the records: " + error.Message, error: true);
            return;
        }
        finally
        {
            loading = false;
            openFile.IsEnabled = openFolder.IsEnabled = true;
        }
        RefreshRows();
    }

    private void RefreshRows()
    {
        if (loading || imported is null)
            return;
        var matches = imported.Rows.Where(applied.Matches);
        visible = sortColumn >= 0 ? RecordView.Sort(matches, (Column)sortColumn, descending) : matches.ToList();
        positions = new Dictionary<string[], int>(visible.Count, ReferenceEqualityComparer.Instance);
        for (int index = 0; index < visible.Count; index++)
            positions[visible[index]] = index;
        grid.ItemsSource = visible;
        export.IsEnabled = visible.Count > 0;
        ShowStatus(RecordView.Summary(visible.Count, imported));
    }

    private void ShowStatus(string text, bool error = false)
    {
        status.Text = text;
        status.Foreground = error ? Brushes.Firebrick : null;
    }

    internal List<string[]> SelectedRows() => grid.SelectedItems.OfType<string[]>()
        .OrderBy(row => positions.TryGetValue(row, out int index) ? index : int.MaxValue).ToList();

    private async void OnGridKey(object? sender, KeyEventArgs args)
    {
        bool command = args.KeyModifiers.HasFlag(KeyModifiers.Control) || args.KeyModifiers.HasFlag(KeyModifiers.Meta);
        if (command && args.Key == Key.C)
        {
            args.Handled = true;
            await CopySelection();
        }
    }

    private async Task CopySelection()
    {
        var rows = SelectedRows();
        if (rows.Count == 0 || Clipboard is null)
            return;
        await Clipboard.SetTextAsync(CsvExport.ToClipboardText(rows));
        ShowStatus($"Copied {rows.Count:N0} rows. Paste them into a spreadsheet.");
    }

    private async Task ExportRows()
    {
        if (visible.Count == 0)
            return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export shown records",
            SuggestedFileName = $"cube-cdrs-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
            DefaultExtension = "csv",
            FileTypeChoices = [new FilePickerFileType("CSV file") { Patterns = ["*.csv"] }],
            ShowOverwritePrompt = true
        });
        if (file is null)
            return;
        try
        {
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek)
                stream.SetLength(0);
            CsvExport.WriteStream(stream, visible);
            ShowStatus($"Exported {visible.Count:N0} records to {file.Name}.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ShowStatus("Couldn't save the file: " + error.Message, error: true);
        }
    }
}

/// <summary>Sets the name screen readers announce for an input.</summary>
internal static class AutomationPropertiesHelper
{
    public static void SetName(Control control, string name) =>
        Avalonia.Automation.AutomationProperties.SetName(control, name);
}
