namespace PopQuiz.Models;

public sealed class PcfgCatalog
{
    public string Version { get; set; } = "1.0";
    public Dictionary<string, PcfgProfile> Profiles { get; set; } = new(StringComparer.Ordinal);
}

public sealed class PcfgProfile
{
    public string AnswerMode { get; set; } = "mcq_only";
    public int WritingStreakThreshold { get; set; } = 3;
    public bool ResetStreakOnWrong { get; set; } = true;
    public TypoToleranceConfig TypoTolerance { get; set; } = new();
    public string DirectionMode { get; set; } = "forward_only";
    public bool GenerateReverse { get; set; }
    public PcfgScheduler Scheduler { get; set; } = new();
}

public sealed class TypoToleranceConfig
{
    public bool Enabled { get; set; }
    public string Mode { get; set; } = "adaptive_by_length";
    public string Algorithm { get; set; } = "damerau_levenshtein";
    public bool IgnoreAccents { get; set; } = true;
    public bool CaseInsensitive { get; set; } = true;
    public bool GermanFoldings { get; set; } = true;
    public List<TypoBracket> Brackets { get; set; } =
    [
        new() { MaxLength = 3, MaxEdits = 0 },
        new() { MaxLength = 8, MaxEdits = 1 },
        new() { MaxLength = 14, MaxEdits = 2 },
        new() { MaxLength = null, MaxEdits = 3 }
    ];
    public bool ShowCorrectionOnTypo { get; set; } = true;
}

public sealed class TypoBracket
{
    public int? MaxLength { get; set; }
    public int MaxEdits { get; set; }
}

public sealed class PcfgScheduler
{
    public string Mode { get; set; } = "weighted_coverage";
    public double CoveragePenalty { get; set; } = 0.5;
    public double TransitionBoost { get; set; } = 0.2;
    public double TransitionCap { get; set; } = 0.5;
    public bool ResetOnComplete { get; set; } = true;
}
