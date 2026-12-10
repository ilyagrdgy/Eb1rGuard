using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Eb1rGuard;

public partial class MainWindow : Window
{
    private List<ProcessRow> _allRows = new();

    public MainWindow()
    {
        InitializeComponent();
        RefreshProcesses();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshProcesses();

    private void RefreshProcesses()
    {
        var rows = new List<ProcessRow>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                string path = "";
                try { path = process.MainModule?.FileName ?? ""; }
                catch { /* Windows may restrict access to another process path. */ }

                rows.Add(new ProcessRow
                {
                    Name = process.ProcessName,
                    Id = process.Id,
                    MemoryMb = Math.Round(process.WorkingSet64 / 1024d / 1024d, 1),
                    Path = path
                });
            }
            catch { /* Process may exit while the list is being read. */ }
            finally { process.Dispose(); }
        }

        _allRows = rows.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
        ApplyFilter();
        StatusText.Text = $"Снимок процессов обновлён: {DateTime.Now:T}. Действия над процессами отключены.";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        if (ProcessGrid is null) return;
        var query = SearchBox.Text.Trim();
        var filtered = string.IsNullOrEmpty(query)
            ? _allRows
            : _allRows.Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                               || x.Path.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        ProcessGrid.ItemsSource = filtered;
        CountText.Text = $"{filtered.Count} / {_allRows.Count} процессов";
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessGrid.SelectedItem is not ProcessRow row || string.IsNullOrWhiteSpace(row.Path) || !File.Exists(row.Path))
        {
            MessageBox.Show("Выбери процесс с доступным путём к исполняемому файлу.",
                "Eb1r Guard", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{row.Path}\"")
        {
            UseShellExecute = true
        });
    }

    public sealed class ProcessRow
    {
        public string Name { get; set; } = "";
        public int Id { get; set; }
        public double MemoryMb { get; set; }
        public string Path { get; set; } = "";
    }
}
