using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PopQuiz.Models;
using PopQuiz.Services;

namespace PopQuiz.Views;

public partial class PcfgEditorWindow : Window
{
    private readonly PcfgService _service;
    private PcfgCatalog _catalog = new();
    private bool _loading;

    public event EventHandler<string>? PcfgLoaded;

    public PcfgEditorWindow(PcfgService service)
    {
        InitializeComponent();
        _service = service;
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(980, workArea.Width * 0.90);
        Height = Math.Min(680, workArea.Height * 0.85);
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) / 2;
        ApplyPreset("Repartir de zéro");
    }

    private void PresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PresetCombo.SelectedItem is ComboBoxItem item)
        {
            ApplyPreset(item.Content?.ToString() ?? "");
        }
    }

    private void ApplyPreset(string preset)
    {
        _loading = true;
        _catalog = preset switch
        {
            "QCM pur" => new PcfgCatalog { Profiles = new(StringComparer.Ordinal) { ["QCM"] = new PcfgProfile() } },
            "Maths" => new PcfgCatalog { Profiles = new(StringComparer.Ordinal) { ["Maths"] = new PcfgProfile { AnswerMode = "mcq_only", DirectionMode = "forward_only" } } },
            "Langues" => new PcfgCatalog { Profiles = new(StringComparer.Ordinal) { ["Langues"] = new PcfgProfile { AnswerMode = "adaptive_writing", DirectionMode = "bidirectional", GenerateReverse = true, TypoTolerance = new TypoToleranceConfig { Enabled = true } } } },
            _ => new PcfgCatalog()
        };
        RefreshProfileList();
        _loading = false;
        RefreshPreview();
    }

    private void RefreshProfileList()
    {
        ProfileList.ItemsSource = _catalog.Profiles.Keys.ToList();
        if (_catalog.Profiles.Count > 0)
        {
            ProfileList.SelectedItem = _catalog.Profiles.Keys.First();
        }
        else
        {
            ClearFields();
        }
    }

    private void ProfileSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ProfileList.SelectedItem is not string name
            || !_catalog.Profiles.TryGetValue(name, out var profile))
        {
            return;
        }
        _loading = true;
        ProfileName.Text = name;
        AnswerMode.SelectedIndex = profile.AnswerMode switch { "writing_only" => 2, "adaptive_writing" => 1, _ => 0 };
        StreakThreshold.Text = profile.WritingStreakThreshold.ToString(CultureInfo.InvariantCulture);
        ResetStreak.IsChecked = profile.ResetStreakOnWrong;
        DirectionMode.SelectedIndex = profile.DirectionMode == "bidirectional" ? 1 : 0;
        GenerateReverse.IsChecked = profile.GenerateReverse;
        CoveragePenalty.Text = profile.Scheduler.CoveragePenalty.ToString(CultureInfo.InvariantCulture);
        TransitionBoost.Text = profile.Scheduler.TransitionBoost.ToString(CultureInfo.InvariantCulture);
        TransitionCap.Text = profile.Scheduler.TransitionCap.ToString(CultureInfo.InvariantCulture);
        ResetCycle.IsChecked = profile.Scheduler.ResetOnComplete;
        TypoEnabled.IsChecked = profile.TypoTolerance.Enabled;
        IgnoreAccents.IsChecked = profile.TypoTolerance.IgnoreAccents;
        CaseInsensitive.IsChecked = profile.TypoTolerance.CaseInsensitive;
        GermanFoldings.IsChecked = profile.TypoTolerance.GermanFoldings;
        ShowCorrection.IsChecked = profile.TypoTolerance.ShowCorrectionOnTypo;
        BracketsText.Text = string.Join(Environment.NewLine, profile.TypoTolerance.Brackets.Select(b =>
            $"{b.MaxLength?.ToString(CultureInfo.InvariantCulture) ?? "null"}={b.MaxEdits}"));
        _loading = false;
        RefreshPreview();
    }

    private void FieldChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (ProfileList.SelectedItem is not string oldName
            || !_catalog.Profiles.TryGetValue(oldName, out var profile))
        {
            RefreshPreview();
            return;
        }
        var newName = ProfileName.Text.Trim();
        if (!string.IsNullOrWhiteSpace(newName) && newName != oldName)
        {
            _catalog.Profiles.Remove(oldName);
            _catalog.Profiles[newName] = profile;
            _loading = true;
            ProfileList.ItemsSource = _catalog.Profiles.Keys.ToList();
            ProfileList.SelectedItem = newName;
            _loading = false;
        }
        profile.AnswerMode = (AnswerMode.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "mcq_only";
        profile.DirectionMode = (DirectionMode.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "forward_only";
        profile.WritingStreakThreshold = int.TryParse(StreakThreshold.Text, out var streak) ? streak : 3;
        profile.ResetStreakOnWrong = ResetStreak.IsChecked == true;
        profile.GenerateReverse = GenerateReverse.IsChecked == true;
        profile.Scheduler.CoveragePenalty = double.TryParse(CoveragePenalty.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var penalty) ? penalty : 0.5;
        profile.Scheduler.TransitionBoost = double.TryParse(TransitionBoost.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var boost) ? boost : 0.2;
        profile.Scheduler.TransitionCap = double.TryParse(TransitionCap.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var cap) ? cap : 0.5;
        profile.Scheduler.ResetOnComplete = ResetCycle.IsChecked == true;
        profile.TypoTolerance.Enabled = TypoEnabled.IsChecked == true;
        profile.TypoTolerance.IgnoreAccents = IgnoreAccents.IsChecked == true;
        profile.TypoTolerance.CaseInsensitive = CaseInsensitive.IsChecked == true;
        profile.TypoTolerance.GermanFoldings = GermanFoldings.IsChecked == true;
        profile.TypoTolerance.ShowCorrectionOnTypo = ShowCorrection.IsChecked == true;
        profile.TypoTolerance.Brackets = ParseBrackets(BracketsText.Text);
        profile.Scheduler.Mode = profile.DirectionMode == "bidirectional" || profile.Scheduler.TransitionBoost > 0
            ? "weighted_coverage_with_transitions" : "weighted_coverage";
        RefreshPreview();
    }

    private static List<TypoBracket> ParseBrackets(string text)
    {
        var result = new List<TypoBracket>();
        foreach (var line in text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split('=');
            if (parts.Length != 2) continue;
            if (!int.TryParse(parts[1].Trim(), out var edits)) continue;
            int? maxLength = parts[0].Trim().Equals("null", StringComparison.OrdinalIgnoreCase)
                ? null
                : int.TryParse(parts[0].Trim(), out var length) ? length : null;
            result.Add(new TypoBracket { MaxLength = maxLength, MaxEdits = edits });
        }
        return result.Count == 0
            ? [new TypoBracket { MaxLength = 3, MaxEdits = 0 }, new TypoBracket { MaxLength = null, MaxEdits = 3 }]
            : result;
    }

    private void RefreshPreview()
    {
        JsonPreview.Text = JsonSerializer.Serialize(_catalog, new JsonSerializerOptions { WriteIndented = true });
        var validation = ValidateCatalog();
        ValidationText.Text = validation ?? "JSON valide";
        ValidationText.Foreground = validation is null
            ? System.Windows.Media.Brushes.LightGreen
            : System.Windows.Media.Brushes.IndianRed;
    }

    private string? ValidateCatalog()
    {
        if (_catalog.Profiles.Count == 0) return "Ajoutez au moins un profil.";
        foreach (var pair in _catalog.Profiles)
        {
            if (string.IsNullOrWhiteSpace(pair.Key)) return "profiles.<nom> : le nom du profil est obligatoire.";
        }
        return null;
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var index = 1;
        var name = "Nouveau";
        while (_catalog.Profiles.ContainsKey(name)) name = $"Nouveau{index++}";
        _catalog.Profiles[name] = new PcfgProfile();
        RefreshProfileList();
        ProfileList.SelectedItem = name;
        RefreshPreview();
    }

    private void DuplicateProfile_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileList.SelectedItem is not string name || !_catalog.Profiles.TryGetValue(name, out var source)) return;
        var copyName = name + " copie";
        var copy = JsonSerializer.Deserialize<PcfgProfile>(JsonSerializer.Serialize(source))!;
        _catalog.Profiles[copyName] = copy;
        RefreshProfileList();
        ProfileList.SelectedItem = copyName;
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileList.SelectedItem is string name)
        {
            _catalog.Profiles.Remove(name);
            RefreshProfileList();
            RefreshPreview();
        }
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Catalogue .pcfg|*.pcfg|JSON|*.json" };
        if (dialog.ShowDialog() != true) return;
        var diagnostic = _service.Load(dialog.FileName);
        if (!diagnostic.IsValid || diagnostic.Catalog is null)
        {
            StatusText.Text = diagnostic.Message ?? "Fichier invalide.";
            return;
        }
        _catalog = diagnostic.Catalog;
        RefreshProfileList();
        StatusText.Text = "Catalogue chargé.";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (ValidateCatalog() is string error)
        {
            System.Windows.MessageBox.Show(error, "Validation .pcfg", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Enregistrer le fichier .pcfg",
            Filter = "Catalogue PopQuiz (.pcfg)|*.pcfg",
            FileName = "default.pcfg"
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _service.Write(dialog.FileName, _catalog);
            PcfgLoaded?.Invoke(this, dialog.FileName);
            StatusText.Text = "Enregistré et rechargé.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            System.Windows.MessageBox.Show(exception.Message, "Erreur d'enregistrement", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClearFields()
    {
        ProfileName.Text = "";
        JsonPreview.Text = "{}";
    }
}
