using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using PopQuiz.Models;
using PopQuiz.Services;
using PopQuiz.Views;

namespace PopQuiz;

public partial class App : System.Windows.Application
{
    private readonly PquizService _pquizService = new();
    private readonly AppSettingsStore _settingsStore = new();
    private readonly DispatcherTimer _timer = new();
    private AppSettings _settings = new();
    private Forms.NotifyIcon? _notifyIcon;
    private System.Drawing.Icon? _trayIcon;
    private PquizPack? _activePack;
    private string? _activePackPath;
    private string? _lastQuestionId;
    private QuizOverlay? _overlay;
    private Forms.ToolStripMenuItem? _pauseMenuItem;
    private Forms.ToolStripMenuItem? _intervalMenu;
    private readonly PcfgService _pcfgService = new();
    private PcfgDiagnostic _pcfgDiagnostic = new();
    private PcfgCatalog? _pcfgCatalog;
    private PcfgProfile _activeProfile = new();
    private QuizSessionService? _sessionService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _settings = _settingsStore.Load();
        CreateTrayIcon();
        _timer.Tick += OnTimerTick;

        var argumentPath = e.Args.FirstOrDefault(argument =>
            argument.EndsWith(".pquiz", StringComparison.OrdinalIgnoreCase)
            || argument.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(argumentPath) && File.Exists(argumentPath))
        {
            TryLoadPack(argumentPath, showErrorDialog: false);
        }

        if (_activePack is null && !string.IsNullOrWhiteSpace(_settings.ActivePackPath) && File.Exists(_settings.ActivePackPath))
        {
            TryLoadPack(_settings.ActivePackPath, showErrorDialog: false);
        }

        if (_activePack is null)
        {
            LoadDefaultPack();
        }

        StartTimer(TimeSpan.FromMinutes(_settings.IntervalMinutes));
        UpdateTrayTooltip();
        new WelcomeWindow().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _timer.Stop();
        _overlay?.Close();
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
        _trayIcon?.Dispose();

        base.OnExit(e);
    }

    private void CreateTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Afficher une question maintenant", null, (_, _) => ShowRandomQuestion());
        _pauseMenuItem = new Forms.ToolStripMenuItem("Mettre en pause le minuteur", null, (_, _) => ToggleTimer());
        menu.Items.Add(_pauseMenuItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Charger un fichier .pquiz...", null, (_, _) => ChoosePack());
        menu.Items.Add("Ouvrir le fichier actif", null, (_, _) => OpenActivePack());
        menu.Items.Add("Recharger le fichier actif", null, (_, _) => ReloadActivePack());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Créer / éditer un fichier .pcfg...", null, (_, _) => OpenPcfgEditor());
        menu.Items.Add("Ouvrir un fichier .pcfg...", null, (_, _) => ChoosePcfg());
        menu.Items.Add(new Forms.ToolStripSeparator());

        _intervalMenu = new Forms.ToolStripMenuItem("Intervalle");
        foreach (var minutes in new[] { 5, 10, 15, 20, 30, 45, 60 })
        {
            var item = new Forms.ToolStripMenuItem($"{minutes} minutes") { Tag = minutes, Checked = minutes == _settings.IntervalMinutes };
            item.Click += (_, _) => SetInterval((int)item.Tag!);
            _intervalMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(_intervalMenu);

        var cornerMenu = new Forms.ToolStripMenuItem("Position de la fenêtre");
        var bottomRight = new Forms.ToolStripMenuItem("Bas à droite") { Checked = !_settings.PopupAtTop };
        var topRight = new Forms.ToolStripMenuItem("Haut à droite") { Checked = _settings.PopupAtTop };
        bottomRight.Click += (_, _) => SetPopupCorner(false, bottomRight, topRight);
        topRight.Click += (_, _) => SetPopupCorner(true, bottomRight, topRight);
        cornerMenu.DropDownItems.Add(bottomRight);
        cornerMenu.DropDownItems.Add(topRight);
        menu.Items.Add(cornerMenu);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quitter", null, (_, _) => Shutdown());

        _trayIcon = TrayIconFactory.Create();
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIcon,
            Text = "PopQuiz",
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ShowRandomQuestion();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_overlay is null || !_overlay.IsVisible)
        {
            ShowRandomQuestion();
        }
    }

    private void ShowRandomQuestion()
    {
        if (_activePack is null || _activePack.Questions.Count == 0)
        {
            Notify("Aucune question disponible dans le fichier actif.");
            return;
        }

        if (_overlay is { IsVisible: true })
        {
            return;
        }

        _sessionService ??= new QuizSessionService(_activePack, _activeProfile);
        var presented = _sessionService.SelectNext();
        var restartTimer = _timer.IsEnabled;
        _overlay = new QuizOverlay(presented, _sessionService, _settings.PopupAtTop);
        _overlay.SnoozeRequested += (_, _) => StartTimer(TimeSpan.FromMinutes(5));
        _overlay.Closed += (_, _) => _overlay = null;
        _overlay.Show();
        if (restartTimer)
        {
            StartTimer(TimeSpan.FromMinutes(_settings.IntervalMinutes));
        }
    }

    private void ToggleTimer()
    {
        if (_timer.IsEnabled)
        {
            _timer.Stop();
            if (_pauseMenuItem is not null)
            {
                _pauseMenuItem.Text = "Reprendre le minuteur";
            }
            Notify("Minuteur en pause.");
            return;
        }

        StartTimer(TimeSpan.FromMinutes(_settings.IntervalMinutes));
        Notify("Minuteur repris.");
    }

    private void StartTimer(TimeSpan interval)
    {
        _timer.Stop();
        _timer.Interval = interval;
        _timer.Start();
        if (_pauseMenuItem is not null)
        {
            _pauseMenuItem.Text = "Mettre en pause le minuteur";
        }
    }

    private void SetInterval(int minutes)
    {
        _settings.IntervalMinutes = minutes;
        _settingsStore.Save(_settings);
        foreach (Forms.ToolStripMenuItem item in _intervalMenu!.DropDownItems)
        {
            item.Checked = (int)item.Tag! == minutes;
        }

        if (_timer.IsEnabled)
        {
            StartTimer(TimeSpan.FromMinutes(minutes));
        }
        Notify($"Intervalle réglé sur {minutes} minutes.");
    }

    private void SetPopupCorner(bool popupAtTop, Forms.ToolStripMenuItem bottomRight, Forms.ToolStripMenuItem topRight)
    {
        _settings.PopupAtTop = popupAtTop;
        bottomRight.Checked = !popupAtTop;
        topRight.Checked = popupAtTop;
        _settingsStore.Save(_settings);
        Notify("Position appliquée à la prochaine question.");
    }

    private void ChoosePack()
    {
        var importWindow = new PackImportWindow(_pquizService);
        importWindow.PackSelected += (_, path) => TryLoadPack(path, showErrorDialog: true);
        importWindow.ShowDialog();
    }

    private void ReloadActivePack()
    {
        if (string.IsNullOrWhiteSpace(_activePackPath))
        {
            Notify("Aucun fichier .pquiz actif à recharger.");
            return;
        }

        TryLoadPack(_activePackPath, showErrorDialog: true);
    }

    private bool TryLoadPack(string path, bool showErrorDialog)
    {
        try
        {
            var pack = _pquizService.Load(path);
            _activePack = pack;
            _activePackPath = Path.GetFullPath(path);
            _lastQuestionId = null;
            LoadActivePcfg();
            _activeProfile = _pcfgService.ResolveProfile(_pcfgCatalog, pack.Type);
            _sessionService = new QuizSessionService(pack, _activeProfile);
            _settings.ActivePackPath = _activePackPath;
            _settingsStore.Save(_settings);
            UpdateTrayTooltip();
            Notify($"Pack chargé : {pack.PackName} ({pack.Questions.Count} questions).");
            new PackSummaryWindow(pack, _activePackPath, _pcfgDiagnostic, _activeProfile).ShowDialog();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            var message = $"Impossible de charger le fichier .pquiz :\n{exception.Message}";
            if (showErrorDialog)
            {
                System.Windows.MessageBox.Show(message, "PopQuiz - fichier invalide", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                Notify("Fichier .pquiz invalide; le pack par défaut sera utilisé.");
            }

            return false;
        }
    }

    private void LoadDefaultPack()
    {
        var executablePackPath = Path.Combine(AppContext.BaseDirectory, "default.pquiz");
        if (!File.Exists(executablePackPath))
        {
            try
            {
                _pquizService.WriteDefaultPack(executablePackPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                executablePackPath = Path.Combine(AppSettingsStore.SettingsDirectory, "default.pquiz");
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(executablePackPath)!);
                    if (!File.Exists(executablePackPath))
                    {
                        _pquizService.WriteDefaultPack(executablePackPath);
                    }
                }
                catch (Exception fallbackException) when (fallbackException is IOException or UnauthorizedAccessException)
                {
                    Notify("Impossible de créer le pack par défaut. Vérifiez les permissions du dossier utilisateur.");
                    return;
                }
            }
        }

        TryLoadPack(executablePackPath, showErrorDialog: false);
    }

    private void OpenActivePack()
    {
        if (string.IsNullOrWhiteSpace(_activePackPath) || !File.Exists(_activePackPath))
        {
            Notify("Le fichier .pquiz actif est introuvable.");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(_activePackPath) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            System.Windows.MessageBox.Show($"Impossible d'ouvrir le fichier :\n{exception.Message}", "PopQuiz", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UpdateTrayTooltip()
    {
        if (_notifyIcon is not null)
        {
            var packName = _activePack?.PackName ?? "Aucun pack";
            _notifyIcon.Text = $"PopQuiz - {packName}"[..Math.Min(63, $"PopQuiz - {packName}".Length)];
        }
    }

    private void LoadActivePcfg()
    {
        if (!string.IsNullOrWhiteSpace(_pcfgDiagnostic.Path) && File.Exists(_pcfgDiagnostic.Path))
        {
            _pcfgDiagnostic = _pcfgService.Load(_pcfgDiagnostic.Path);
        }
        else
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "default.pcfg"),
                Path.Combine(AppSettingsStore.SettingsDirectory, "default.pcfg")
            };
            var found = candidates.FirstOrDefault(File.Exists);
            _pcfgDiagnostic = found is null
                ? new PcfgDiagnostic { IsValid = false, Message = "Aucun .pcfg actif." }
                : _pcfgService.Load(found);
        }
        _pcfgCatalog = _pcfgDiagnostic.IsValid ? _pcfgDiagnostic.Catalog : null;
    }

    private void ChoosePcfg()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Ouvrir un catalogue .pcfg",
            Filter = "Catalogue PopQuiz (.pcfg)|*.pcfg|JSON (*.json)|*.json"
        };
        if (dialog.ShowDialog() == true)
        {
            _pcfgDiagnostic = _pcfgService.Load(dialog.FileName);
            _pcfgCatalog = _pcfgDiagnostic.IsValid ? _pcfgDiagnostic.Catalog : null;
            if (_activePack is not null)
            {
                _activeProfile = _pcfgService.ResolveProfile(_pcfgCatalog, _activePack.Type);
                _sessionService = new QuizSessionService(_activePack, _activeProfile);
                new PackSummaryWindow(_activePack, _activePackPath, _pcfgDiagnostic, _activeProfile).ShowDialog();
            }
            Notify(_pcfgDiagnostic.IsValid
                ? $"Catalogue .pcfg chargé : {Path.GetFileName(dialog.FileName)}"
                : $"Catalogue .pcfg invalide : {_pcfgDiagnostic.Message}");
        }
    }

    private void OpenPcfgEditor()
    {
        var editor = new PcfgEditorWindow(_pcfgService);
        editor.PcfgLoaded += (_, path) =>
        {
            _pcfgDiagnostic = _pcfgService.Load(path);
            _pcfgCatalog = _pcfgDiagnostic.IsValid ? _pcfgDiagnostic.Catalog : null;
            if (_activePack is not null)
            {
                _activeProfile = _pcfgService.ResolveProfile(_pcfgCatalog, _activePack.Type);
                _sessionService = new QuizSessionService(_activePack, _activeProfile);
            }
            Notify(_pcfgDiagnostic.IsValid ? "Profil .pcfg rechargé." : "Le fichier .pcfg n'a pas pu être rechargé.");
        };
        editor.ShowDialog();
    }

    private void Notify(string message)
    {
        _notifyIcon?.ShowBalloonTip(2500, "PopQuiz", message, Forms.ToolTipIcon.Info);
    }
}