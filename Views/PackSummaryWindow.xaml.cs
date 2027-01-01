using System.IO;
using System.Windows;
using PopQuiz.Models;
using PopQuiz.Services;

namespace PopQuiz.Views;

public partial class PackSummaryWindow : Window
{
    public PackSummaryWindow(PquizPack pack, string? packPath, PcfgDiagnostic pcfg, PcfgProfile profile)
    {
        InitializeComponent();
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(620, workArea.Width * 0.90);
        Height = Math.Min(560, workArea.Height * 0.85);
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) / 2;

        PackInfo.Text = $"Nom : {pack.PackName}\nVersion : {pack.Version}\nQuestions : {pack.Questions.Count}\nType : {pack.Type ?? "Aucun"}";
        if (pcfg.IsValid)
        {
            PcfgInfo.Text = $"Actif : {Path.GetFileName(pcfg.Path)}\nProfil résolu : {(string.IsNullOrWhiteSpace(pack.Type) ? "Fallback par défaut (QCM pur)" : pack.Type)}";
        }
        else
        {
            PcfgInfo.Text = "Inactif : Aucun .pcfg actif — fonctionnement standard.";
            if (!string.IsNullOrWhiteSpace(pcfg.Message) && pcfg.Path is not null)
            {
                PcfgInfo.Text += $"\nAvertissement : {pcfg.Message}";
            }
        }

        DiagnosticInfo.Text = pcfg.IsValid
            ? "Pack : Valide\n.pcfg : Valide"
            : pcfg.Path is null
                ? "Pack : Valide\n.pcfg : Avertissements — aucun catalogue chargé"
                : $"Pack : Valide\n.pcfg : Avertissements\nFichier : {pcfg.Path}" +
                  (pcfg.Line.HasValue ? $"\nLigne {pcfg.Line}, colonne {pcfg.Column}" : "") +
                  (string.IsNullOrWhiteSpace(pcfg.Message) ? "" : $"\n{pcfg.Message}");

        var pure = profile.AnswerMode == "mcq_only"
            && profile.DirectionMode == "forward_only"
            && (profile.Scheduler.Mode == "standard" || profile.Scheduler.Mode == "unweighted");
        ModeInfo.Text = pure
            ? "QCM pur : mcq_only + forward_only + tirage standard."
            : "Avancé : " + string.Join(" + ", EnabledMechanics(profile));
    }

    private static IEnumerable<string> EnabledMechanics(PcfgProfile profile)
    {
        if (profile.AnswerMode != "mcq_only") yield return profile.AnswerMode == "writing_only" ? "saisie écrite" : "saisie écrite adaptative";
        if (profile.TypoTolerance.Enabled) yield return "tolérance aux fautes (Damerau-Levenshtein)";
        if (profile.DirectionMode == "bidirectional") yield return "bidirectionnel";
        if (profile.Scheduler.Mode.Contains("weighted")) yield return "planificateur pondéré";
        if (profile.Scheduler.Mode.Contains("transitions")) yield return "mémoire des transitions";
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => Close();
}
