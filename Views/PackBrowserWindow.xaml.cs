using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PopQuiz.Views;

public partial class PackBrowserWindow : Window
{
    private readonly ObservableCollection<BrowserItem> _items = [];
    private string? _currentDirectory;

    public string? SelectedPath { get; private set; }

    public PackBrowserWindow()
    {
        InitializeComponent();
        ItemsList.ItemsSource = _items;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var initialDirectory = Directory.Exists(documents)
            ? documents
            : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        NavigateTo(initialDirectory);
    }

    private void NavigateTo(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            var directories = Directory.GetDirectories(fullPath)
                .Select(directory => new BrowserItem(Path.GetFileName(directory), directory, true))
                .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase);
            var files = Directory.GetFiles(fullPath)
                .Where(file => string.Equals(Path.GetExtension(file), ".pquiz", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Path.GetExtension(file), ".json", StringComparison.OrdinalIgnoreCase))
                .Select(file => new BrowserItem(Path.GetFileName(file), file, false))
                .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase);

            _items.Clear();
            foreach (var item in directories.Concat(files))
            {
                _items.Add(item);
            }

            _currentDirectory = fullPath;
            PathBox.Text = fullPath;
            StatusText.Text = $"{directories.Count()} dossier(s) · {files.Count()} pack(s)";
            EmptyText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ChooseButton.IsEnabled = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            StatusText.Text = exception.Message;
        }
    }

    private void Up_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDirectory is not null && Directory.GetParent(_currentDirectory) is { } parent)
        {
            NavigateTo(parent.FullName);
        }
    }

    private void PathBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            NavigateTo(PathBox.Text);
        }
    }

    private void ItemsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ChooseButton.IsEnabled = ItemsList.SelectedItem is BrowserItem { IsDirectory: false };
    }

    private void ItemsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsList.SelectedItem is not BrowserItem item)
        {
            return;
        }

        if (item.IsDirectory)
        {
            NavigateTo(item.FullPath);
        }
        else
        {
            SelectFile(item.FullPath);
        }
    }

    private void Choose_Click(object sender, RoutedEventArgs e)
    {
        if (ItemsList.SelectedItem is BrowserItem { IsDirectory: false } item)
        {
            SelectFile(item.FullPath);
        }
    }

    private void SelectFile(string path)
    {
        SelectedPath = path;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private sealed class BrowserItem(string name, string fullPath, bool isDirectory)
    {
        public string Name { get; } = name;
        public string FullPath { get; } = fullPath;
        public bool IsDirectory { get; } = isDirectory;
        public string Glyph => IsDirectory ? "▰" : "▤";
        public string KindLabel => IsDirectory ? "DOSSIER" : Path.GetExtension(Name).TrimStart('.').ToUpperInvariant();
        public System.Windows.Media.Brush GlyphBrush => IsDirectory
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(113, 217, 198))
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(167, 146, 230));
    }
}