using MagicRestorer.Models;
using MagicRestorer.Services;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace MagicRestorer;

public sealed class InterruptedJobsWindow : Window
{
    private readonly JobRecoveryService _recovery;
    private readonly DataGrid _grid = new();
    private readonly TextBlock _summary = new();
    private readonly Button _delete = new();

    public event EventHandler? JobsChanged;

    public InterruptedJobsWindow(IEnumerable<string> workspaceRoots)
    {
        var roots = workspaceRoots.Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        _recovery = new JobRecoveryService(roots);
        Title = L("InterruptedJobsTitle");
        Width = 1050;
        Height = 560;
        MinWidth = 780;
        MinHeight = 400;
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

        _summary.Text = L("InterruptedJobsLoading");
        _summary.Foreground = (Brush)FindResource("MutedTextBrush");
        _summary.Margin = new Thickness(4, 0, 4, 10);
        layout.Children.Add(_summary);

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
        _grid.Columns.Add(Column(L("InterruptedUpdated"), nameof(InterruptedJobRow.UpdatedDisplay), 145));
        _grid.Columns.Add(Column(L("InterruptedInput"), nameof(InterruptedJobRow.InputName), 1, true));
        _grid.Columns.Add(Column(L("InterruptedStatus"), nameof(InterruptedJobRow.Status), 100));
        _grid.Columns.Add(Column(L("InterruptedStage"), nameof(InterruptedJobRow.LastCompletedStage), 135));
        _grid.Columns.Add(Column(L("InterruptedSize"), nameof(InterruptedJobRow.SizeDisplay), 100));
        _grid.SelectionChanged += (_, _) => UpdateDeleteState();
        Grid.SetRow(_grid, 1);
        layout.Children.Add(_grid);

        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        _delete.Content = L("DeleteInterruptedJob");
        _delete.Click += Delete_Click;
        _delete.IsEnabled = false;
        buttons.Children.Add(_delete);
        buttons.Children.Add(MakeButton(L("HistoryRefresh"), async (_, _) => await RefreshAsync()));
        buttons.Children.Add(MakeButton(L("HistoryClose"), (_, _) => Close()));
        Grid.SetRow(buttons, 2);
        layout.Children.Add(buttons);
        return layout;
    }

    private async Task RefreshAsync()
    {
        _delete.IsEnabled = false;
        _summary.Text = L("InterruptedJobsLoading");
        try
        {
            var rows = await Task.Run(() => _recovery.FindRecoverable()
                .Select(manifest => new InterruptedJobRow(
                    manifest.WorkspacePath,
                    manifest.Settings?.InputPath ?? string.Empty,
                    manifest.Status,
                    manifest.LastCompletedStage,
                    manifest.UpdatedAt,
                    WorkspaceStorageService.GetDirectorySize(manifest.WorkspacePath, CancellationToken.None)))
                .ToArray());
            _grid.ItemsSource = rows;
            _summary.Text = rows.Length == 0
                ? L("InterruptedJobsNone")
                : L("InterruptedJobsSummary", rows.Length, rows.Sum(row => row.SizeBytes) / 1_073_741_824d);
            UpdateDeleteState();
        }
        catch (Exception ex)
        {
            _grid.ItemsSource = Array.Empty<InterruptedJobRow>();
            _summary.Text = L("DeleteJobFailed", ex.Message);
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_grid.SelectedItem is not InterruptedJobRow row || !row.CanDelete) return;
        var answer = MessageBox.Show(this,
            L("DeleteJobQuestion", row.InputName, row.Status, row.SizeBytes / 1_073_741_824d, row.WorkspacePath),
            L("DeleteInterruptedJob"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        _delete.IsEnabled = false;
        try
        {
            var result = await Task.Run(() => _recovery.DeleteRecoverableJob(row.WorkspacePath));
            JobsChanged?.Invoke(this, EventArgs.Empty);
            MessageBox.Show(this,
                L("DeleteJobComplete", result.ReleasedBytes / 1_073_741_824d, result.ArchivedManifestPath),
                L("DeleteInterruptedJob"), MessageBoxButton.OK, MessageBoxImage.Information);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L("DeleteJobFailed", ex.Message), L("DeleteInterruptedJob"),
                MessageBoxButton.OK, MessageBoxImage.Error);
            await RefreshAsync();
        }
    }

    private void UpdateDeleteState()
        => _delete.IsEnabled = _grid.SelectedItem is InterruptedJobRow { CanDelete: true };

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

    private sealed record InterruptedJobRow(
        string WorkspacePath,
        string InputPath,
        JobManifestStatus Status,
        string LastCompletedStage,
        DateTimeOffset UpdatedAt,
        long SizeBytes)
    {
        public string InputName => Path.GetFileName(InputPath);
        public string UpdatedDisplay => UpdatedAt.LocalDateTime.ToString("g");
        public string SizeDisplay => $"{SizeBytes / 1_073_741_824d:0.00} GiB";
        public bool CanDelete => Status is JobManifestStatus.Interrupted or JobManifestStatus.Failed;
    }

    private static string L(string key, params object?[] arguments) => LocalizationService.T(key, arguments);
}
