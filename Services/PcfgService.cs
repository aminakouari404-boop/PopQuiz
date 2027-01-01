using System.IO;
using System.Text;
using System.Text.Json;
using PopQuiz.Models;

namespace PopQuiz.Services;

public sealed class PcfgDiagnostic
{
    public bool IsValid { get; init; }
    public string? Path { get; init; }
    public string? Message { get; init; }
    public int? Line { get; init; }
    public int? Column { get; init; }
    public PcfgCatalog? Catalog { get; init; }
}

public sealed class PcfgService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public PcfgDiagnostic Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return new PcfgDiagnostic { IsValid = false, Message = "Aucun .pcfg actif." };
        }

        try
        {
            var json = File.ReadAllText(path);
            var catalog = JsonSerializer.Deserialize<PcfgCatalog>(json, JsonOptions)
                ?? throw new InvalidDataException("Le document JSON est vide.");
            var validation = Validate(catalog);
            if (validation is not null)
            {
                return new PcfgDiagnostic { IsValid = false, Path = path, Message = validation };
            }
            return new PcfgDiagnostic { IsValid = true, Path = path, Catalog = catalog };
        }
        catch (JsonException exception)
        {
            return new PcfgDiagnostic
            {
                IsValid = false,
                Path = path,
                Message = exception.Message,
                Line = exception.LineNumber >= 0 ? checked((int)exception.LineNumber + 1) : null,
                Column = exception.BytePositionInLine >= 0 ? checked((int)exception.BytePositionInLine + 1) : null
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return new PcfgDiagnostic { IsValid = false, Path = path, Message = exception.Message };
        }
    }

    public PcfgProfile ResolveProfile(PcfgCatalog? catalog, string? packType)
    {
        if (catalog is null || string.IsNullOrWhiteSpace(packType)
            || !catalog.Profiles.TryGetValue(packType, out var profile))
        {
            return new PcfgProfile
            {
                AnswerMode = "mcq_only",
                DirectionMode = "forward_only",
                Scheduler = new PcfgScheduler
                {
                    Mode = "standard",
                    CoveragePenalty = 1,
                    TransitionBoost = 0,
                    TransitionCap = 0,
                    ResetOnComplete = false
                }
            };
        }
        return profile;
    }

    public void Write(string path, PcfgCatalog catalog)
    {
        var validation = Validate(catalog);
        if (validation is not null)
        {
            throw new InvalidDataException(validation);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? AppSettingsStore.SettingsDirectory);
        File.WriteAllText(path, JsonSerializer.Serialize(catalog, JsonOptions), new UTF8Encoding(false));
    }

    private static string? Validate(PcfgCatalog catalog)
    {
        if (catalog.Profiles is null)
        {
            return "Le champ 'profiles' est obligatoire.";
        }
        foreach (var pair in catalog.Profiles)
        {
            var prefix = $"profiles.{pair.Key}";
            var profile = pair.Value;
            if (profile is null)
            {
                return $"{prefix} doit être un objet.";
            }
            if (profile.AnswerMode is not ("mcq_only" or "adaptive_writing" or "writing_only"))
            {
                return $"{prefix}.answerMode doit valoir mcq_only, adaptive_writing ou writing_only.";
            }
            if (profile.DirectionMode is not ("forward_only" or "bidirectional"))
            {
                return $"{prefix}.directionMode doit valoir forward_only ou bidirectional.";
            }
            if (profile.WritingStreakThreshold < 1)
            {
                return $"{prefix}.writingStreakThreshold doit etre superieur ou egal a 1.";
            }
            if (profile.Scheduler is null)
            {
                return $"{prefix}.scheduler est obligatoire.";
            }
            if (profile.Scheduler.Mode is not ("weighted_coverage" or "weighted_coverage_with_transitions"))
            {
                return $"{prefix}.scheduler.mode est invalide.";
            }
            if (profile.Scheduler.CoveragePenalty < 0 || profile.Scheduler.CoveragePenalty > 1
                || profile.Scheduler.TransitionBoost < 0
                || profile.Scheduler.TransitionCap < 0)
            {
                return $"{prefix}.scheduler contient une valeur numerique hors limites.";
            }
            if (profile.TypoTolerance is not null)
            {
                if (profile.TypoTolerance.Algorithm != "damerau_levenshtein")
                {
                    return $"{prefix}.typoTolerance.algorithm doit valoir damerau_levenshtein.";
                }
                if (profile.TypoTolerance.Brackets is null)
                {
                    return $"{prefix}.typoTolerance.brackets est obligatoire.";
                }
                for (var i = 0; i < profile.TypoTolerance.Brackets.Count; i++)
                {
                    var bracket = profile.TypoTolerance.Brackets[i];
                    if (bracket is null || bracket.MaxEdits < 0
                        || (bracket.MaxLength.HasValue && bracket.MaxLength.Value < 0))
                    {
                        return $"{prefix}.typoTolerance.brackets[{i}] est invalide.";
                    }
                }
            }
        }
        return null;
    }
}
