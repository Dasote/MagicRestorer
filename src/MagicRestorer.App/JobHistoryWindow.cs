using MagicRestorer.Models;
using MagicRestorer.Services;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace MagicRestorer;

public sealed class JobHistoryWindow : Window
{
    private readonly IReadOnlyList<string> _roots;
    private readonly JobHistoryService _history = new();
    private readonly DataGrid _grid = new();
    private readonly TextBlock _usage = new();
    private readonly Button _cleanup = new();

    public JobHistoryWindow(IEnumerable<string> workspaceRoots)
    {
        _roots = workspaceRoots.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        Title = L("HistoryTitle");
        Width = 1000;
        Height = 620;
        MinWidth = 760;
        MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = BuildContent();
        Loaded += async (_, _) => await RefreshAsync();
    }

    private UIElement BuildContent()
    {
        var layout = new Grid { Margin = new Thickness(16) };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _usage.Text = L("HistoryLoading");
        _usage.Foreground = (Brush)FindResource("MutedTextBrush");
        _usage.Margin = new Thickness(4, 0, 4, 10);
        layout.Children.Add(_usage);

        _grid.AutoGenerateColumns = false;
        _grid.IsReadOnly = true;
        _grid.SelectionMode = DataGridSelectionMode.Single;
        _grid.HeadersVisibility = DataGridHeadersVisibility.Column;
        _grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
        _grid.Background = (Brush)FindResource("PanelBackgroundBrush");
        _grid.Foreground = (Brush)FindResource("TextBrush");
        _grid.BorderBrush = (Brush)FindResource("BorderBrush");
        _grid.RowBackground = (Brush)FindResource("PanelBackgroundBrush");
        _grid.AlternatingRowBackground = (Brush)FindResource("PanelBackgroundAltBrush");
        _grid.HorizontalGridLinesBrush = (Brush)FindResource("BorderBrush");
        _grid.Columns.Add(Column(L("HistoryCompleted"), nameof(JobHistoryEntry.CompletedDisplay), 145));
        _grid.Columns.Add(Column(L("HistoryInput"), nameof(JobHistoryEntry.InputName), 1, true));
        _grid.Columns.Add(Column(L("HistoryRange"), nameof(JobHistoryEntry.RangeSummary), 185));
        _grid.Columns.Add(Column(L("HistoryOutput"), nameof(JobHistoryEntry.OutputSummary), 210));
        _grid.Columns.Add(Column(L("HistoryElapsed"), nameof(JobHistoryEntry.DurationSummary), 90));
        Grid.SetRow(_grid, 1);
        layout.Children.Add(_grid);

        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(MakeButton(L("HistoryOpenOutput"), (_, _) => OpenSelected(entry => entry.OutputPath, selectFile: true)));
        buttons.Children.Add(MakeButton(L("HistoryOpenLog"), (_, _) => OpenSelected(entry => entry.LogPath, selectFile: false)));
        buttons.Children.Add(MakeButton(L("HistoryOpenWorkspace"), (_, _) => OpenSelected(entry => entry.WorkspacePath, selectFile: false)));
        buttons.Children.Add(MakeButton(L("HistoryRefresh"), async (_, _) => await RefreshAsync()));
        _cleanup.Content = L("HistoryCleanup");
        _cleanup.Click += Cleanup_Click;
        buttons.Children.Add(_cleanup);
        var close = MakeButton(L("HistoryClose"), (_, _) => Close());
        buttons.Children.Add(close);
        Grid.SetRow(buttons, 2);
        layout.Children.Add(buttons);
        return layout;
    }

    private static DataGridTextColumn Column(string header, string path, double width, bool star = false)
        => new()
        {
            Header = header,
            Binding = new Binding(path),
            Width = star ? new DataGridLength(width, DataGridLengthUnitType.Star) : new DataGridLength(width)
        };

    private static Button MakeButton(string text, RoutedEventHandler handler)
    {
        var button = new Button { Content = text };
        button.Click += handler;
        return button;
    }

    private async Task RefreshAsync()
    {
        _grid.ItemsSource = _history.Load(_roots);
        try
        {
            var usage = await WorkspaceStorageService.MeasureUsageAsync(_roots[0], CancellationToken.None);
            _usage.Text = L("HistoryUsage", usage.RootPath, usage.TotalBytes / 1_073_741_824d,
                usage.CompletedJobCount, usage.RecoverableJobCount, usage.CompletedJobBytes / 1_073_741_824d);
            _cleanup.IsEnabled = usage.CompletedJobCount > 0;
        }
        catch (Exception ex)
        {
            _usage.Text = L("HistoryUsageFailed", ex.Message);
            _cleanup.IsEnabled = false;
        }
    }

    private async void Cleanup_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(this, L("HistoryCleanupQuestion"), L("HistoryCleanup"),
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;
        try
        {
            var released = WorkspaceStorageService.CleanupCompletedJobs(_roots[0]);
            MessageBox.Show(this, L("HistoryCleanupComplete", released / 1_073_741_824d),
                L("HistoryCleanup"), MessageBoxButton.OK, MessageBoxImage.Information);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L("HistoryCleanupFailed", ex.Message), L("HistoryCleanup"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenSelected(Func<JobHistoryEntry, string> selector, bool selectFile)
    {
        if (_grid.SelectedItem is not JobHistoryEntry entry) return;
        var path = selector(entry);
        if (string.IsNullOrWhiteSpace(path) || (!File.Exists(path) && !Directory.Exists(path)))
        {
            MessageBox.Show(this, L("HistoryPathMissing", path), Title, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (selectFile && File.Exists(path))
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        else if (File.Exists(path))
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else
            Process.Start(new ProcessStartInfo("explorer.exe", path) { UseShellExecute = true });
    }

    private static string L(string key, params object?[] arguments) => LocalizationService.T(key, arguments);
}
