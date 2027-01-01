using System.IO;
using System.Windows;
using System.Windows.Media;
using PopQuiz.Services;

namespace PopQuiz.Views;

public partial class PackImportWindow : Window
{
    private readonly PquizService _pquizService;
    private string? _selectedPath;

    public event EventHandler<string>? PackSelected;

    public PackImportWindow(PquizService pquizService)
    {
        InitializeComponent();
        _pquizService = pquizService;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var browser = new PackBrowserWindow { Owner = this };
        if (browser.ShowDialog() == true && browser.SelectedPath is not null)
        {
            InspectFile(browser.SelectedPath);
        }
    }

    private void DropZone_DragEnter(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) ? System.Windows.DragDropEffects.Copy : System.Windows.DragDropEffects.None;
        DropZone.BorderBrush = e.Effects == System.Windows.DragDropEffects.Copy
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(113, 217, 198))
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(65, 81, 94));
        e.Handled = true;
    }

    private void DropZone_Drop(object sender, System.Windows.DragEventArgs e)
    {
        DropZone.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(65, 81, 94));
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            InspectFile(paths[0]);
        }
    }

    private void InspectFile(string path)
    {
        _selectedPath = null;
        LoadButton.IsEnabled = false;
        StatusText.Visibility = Visibility.Collapsed;

        try
        {
            var pack = _pquizService.Load(path);
            _selectedPath = Path.GetFullPath(path);
            SelectedFileText.Text = Path.GetFileName(path);
            PackDetailsText.Text = $"{pack.PackName} · {pack.Questions.Count} question{(pack.Questions.Count == 1 ? string.Empty : "s")} · version {pack.Version}";
            PackDetailsText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(130, 224, 200));
            LoadButton.IsEnabled = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            SelectedFileText.Text = Path.GetFileName(path);
            PackDetailsText.Text = "Ce fichier ne peut pas être utilisé tel quel.";
            PackDetailsText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(235, 145, 151));
            StatusText.Text = exception.Message;
            StatusText.Visibility = Visibility.Visible;
        }
    }

    private void Load_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPath is not null)
        {
            PackSelected?.Invoke(this, _selectedPath);
            DialogResult = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}